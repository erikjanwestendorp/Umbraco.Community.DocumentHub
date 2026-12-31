using System.Reflection;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Sources.Media;
using MediaItem = Umbraco.Cms.Core.Models.Media;

namespace Umbraco.Community.DocumentHub.Tests.Sources.Media;

[TestFixture]
public class MediaDocumentSourceTests
{
    private const int Root = -1;
    private const int RecycleBin = -21;

    private static readonly DateTime Updated = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private MediaTree _tree = null!;
    private Dictionary<string, byte[]> _storage = null!;

    [SetUp]
    public void SetUp()
    {
        _tree = new MediaTree();
        _storage = [];
    }

    [Test]
    public async Task WithoutFolder_TheRootIsListed_WithTheMetadataOfTheMediaItem()
    {
        IMedia manual = AddFile("Product manual", "/media/abc/product-manual.pdf", size: "1234");
        AddFile("Photo", "/media/def/photo.jpg");
        IMedia folder = AddFolder("Folder");
        AddFile("Nested", "/media/ghi/nested.pdf", folder);

        IReadOnlyList<DocumentMetadata> documents = await Source().GetDocumentsAsync(Context());

        DocumentMetadata document = documents.Single();
        Assert.Multiple(() =>
        {
            Assert.That(document.Id, Is.EqualTo(manual.Key.ToString()));
            Assert.That(document.DisplayName, Is.EqualTo("Product manual"));
            Assert.That(document.FileName, Is.EqualTo("product-manual.pdf"));
            Assert.That(document.MimeType, Is.EqualTo("application/pdf"));
            Assert.That(document.Size, Is.EqualTo(1234));
            Assert.That(document.Modified, Is.EqualTo(new DateTimeOffset(Updated)));
            Assert.That(document.SourceUrl, Is.Null);
        });
    }

    [TestCase("false", new[] { "In folder" })]
    [TestCase("true", new[] { "In folder", "In subfolder" })]
    public async Task Folder_LimitsTheList(string includeSubdirectories, string[] expected)
    {
        IMedia folder = AddFolder("Manuals");
        AddFile("At the root", "/media/1/a.pdf");
        AddFile("In folder", "/media/2/b.pdf", folder);
        AddFile("In subfolder", "/media/3/c.pdf", AddFolder("Old", folder));

        IReadOnlyList<DocumentMetadata> documents = await Source().GetDocumentsAsync(Context(folder.Key.ToString(), includeSubdirectories));

        Assert.That(documents.Select(document => document.DisplayName), Is.EqualTo(expected));
    }

    [Test]
    public async Task RecycleBin_AndItemsWithoutFile_AreLeftOut()
    {
        AddFile("Visible", "/media/1/a.pdf");
        AddFile("No file", null);
        AddFile("Deleted", "/media/2/b.pdf", parentId: RecycleBin);

        IReadOnlyList<DocumentMetadata> documents = await Source().GetDocumentsAsync(Context(includeSubdirectories: "true"));

        Assert.That(documents.Select(document => document.DisplayName), Is.EqualTo(new[] { "Visible" }));
    }

    [Test]
    public async Task FilePath_IsAlsoReadFromJson()
    {
        IMedia media = AddFile("Cropper", """{"src":"/media/1/cropper.pdf","crops":[]}""");
        _storage["1/cropper.pdf"] = [1];

        IReadOnlyList<DocumentMetadata> documents = await Source().GetDocumentsAsync(Context());
        await using DocumentContent? content = await Source().GetContentAsync(Context(), media.Key.ToString());

        Assert.Multiple(() =>
        {
            Assert.That(documents.Single().FileName, Is.EqualTo("cropper.pdf"));
            Assert.That(content, Is.Not.Null);
        });
    }

    [Test]
    public async Task AllPages_AreRead()
    {
        for (int index = 0; index < MediaDocumentSource.PageSize + 1; index++)
        {
            AddFile("File " + index, $"/media/{index}/file.pdf");
        }

        Assert.That(await Source().GetDocumentsAsync(Context()), Has.Count.EqualTo(MediaDocumentSource.PageSize + 1));
    }

    [Test]
    public async Task Content_IsReadFromTheMediaFileSystem()
    {
        IMedia media = AddFile("Manual", "/media/abc/manual.pdf");
        _storage["abc/manual.pdf"] = "%PDF-1.7"u8.ToArray();

        await using DocumentContent? content = await Source().GetContentAsync(Context(), media.Key.ToString());

        using var reader = new StreamReader(content!.Content, Encoding.UTF8);
        Assert.That(await reader.ReadToEndAsync(), Is.EqualTo("%PDF-1.7"));
        Assert.That(content.Metadata.Id, Is.EqualTo(media.Key.ToString()));
    }

    [Test]
    public async Task Content_IsOnlyServed_ForDocumentsOfTheCollection()
    {
        IMedia folder = AddFolder("Manuals");
        IMedia[] refused =
        [
            AddFile("Outside", "/media/1/a.pdf"),
            AddFile("Subfolder", "/media/2/b.pdf", AddFolder("Old", folder)),
            AddFile("Extension", "/media/3/c.docx", folder),
            AddFile("Deleted", "/media/4/d.pdf", parentId: RecycleBin),
            AddFile("Missing in storage", "/media/5/e.pdf", folder),
            folder,
        ];
        foreach (string path in new[] { "1/a.pdf", "2/b.pdf", "3/c.docx", "4/d.pdf" })
        {
            _storage[path] = [1];
        }

        string[] ids = [.. refused.Select(media => media.Key.ToString()), Guid.NewGuid().ToString(), "", "1/a.pdf", "../a.pdf"];
        foreach (string id in ids)
        {
            Assert.That(await Source().GetContentAsync(Context(folder.Key.ToString()), id), Is.Null, id);
        }
    }

    [Test]
    public void InvalidFolder_IsReported()
    {
        IMedia file = AddFile("File", "/media/1/a.pdf");
        IMedia deleted = AddFolder("Deleted", parentId: RecycleBin);

        Assert.Multiple(() =>
        {
            Assert.That(Error("Manuals"), Does.Contain("Settings:Folder").And.Contain("'manuals'"));
            Assert.That(Error(Guid.NewGuid().ToString()), Does.Contain("does not exist"));
            Assert.That(Error(deleted.Key.ToString()), Does.Contain("recycle bin"));
            Assert.That(Error(file.Key.ToString()), Does.Contain("not a folder"));
        });

        string Error(string folder) => Assert.ThrowsAsync<DocumentSourceException>(() => Source().GetDocumentsAsync(Context(folder)))!.Message;
    }

    private IMedia AddFolder(string name, IMedia? parent = null, int parentId = Root)
        => _tree.Add(name, MediaTree.FolderType, parent, parentId, Updated);

    private IMedia AddFile(string name, string? file, IMedia? parent = null, int parentId = Root, string? size = null)
    {
        IMedia media = _tree.Add(name, MediaTree.FileType, parent, parentId, Updated);
        media.SetValue("umbracoFile", file);
        media.SetValue("umbracoBytes", size);
        return media;
    }

    private MediaDocumentSource Source()
    {
        // Created by the container, because the constructor differs between Umbraco versions.
        MediaFileManager fileManager = new ServiceCollection()
            .AddSingleton(StorageFileSystem.Create(_storage))
            .AddSingleton(Fake<IMediaPathScheme>.Create((method, _) => throw new NotSupportedException(method.Name)))
            .AddSingleton<ILogger<MediaFileManager>>(NullLogger<MediaFileManager>.Instance)
            .AddSingleton(MediaTree.ShortStringHelper)
            .AddSingleton(new Lazy<ICoreScopeProvider>(() => throw new NotSupportedException()))
            .AddSingleton<MediaFileManager>()
            .BuildServiceProvider()
            .GetRequiredService<MediaFileManager>();
        return new MediaDocumentSource(_tree.Service, fileManager, new MediaUrlGeneratorCollection(() => [new PathGenerator()]));
    }

    private static DocumentSourceContext Context(string? folder = null, string includeSubdirectories = "false")
        => new("manuals", new Dictionary<string, string?> { ["Folder"] = folder, ["IncludeSubdirectories"] = includeSubdirectories }, [".pdf"]);

    /// <summary>Reads both formats, like the generators of the upload field and the image cropper in Umbraco.</summary>
    private sealed class PathGenerator : IMediaUrlGenerator
    {
        public bool TryGetMediaPath(string? propertyEditorAlias, object? value, out string? mediaPath)
        {
            string? text = value?.ToString();
            mediaPath = text?.StartsWith('{') == true
                ? System.Text.Json.JsonDocument.Parse(text).RootElement.GetProperty("src").GetString()
                : text;
            return !string.IsNullOrEmpty(mediaPath);
        }
    }

    /// <summary>A storage without physical paths, such as a blob container: anything but reading by relative path fails.</summary>
    private static class StorageFileSystem
    {
        public static IFileSystem Create(Dictionary<string, byte[]> files) => Fake<IFileSystem>.Create((method, arguments) => method.Name switch
        {
            nameof(IFileSystem.GetRelativePath) => ((string)arguments[0]!)["/media/".Length..],
            nameof(IFileSystem.FileExists) => files.ContainsKey((string)arguments[0]!),
            nameof(IFileSystem.OpenFile) => new MemoryStream(files[(string)arguments[0]!]),
            _ => throw new NotSupportedException(method.Name),
        });
    }

    private sealed class MediaTree
    {
        public static readonly IShortStringHelper ShortStringHelper = Fake<IShortStringHelper>.Create((_, arguments) => arguments[0]);

        public static readonly IMediaType FolderType = new MediaType(ShortStringHelper, Root) { Alias = "Folder", Name = "Folder" };

        public static readonly IMediaType FileType = CreateFileType();

        private readonly List<IMedia> _items = [];

        public MediaTree() => Service = Fake<IMediaService>.Create((method, arguments) => method.Name switch
        {
            nameof(IMediaService.GetById) => _items.SingleOrDefault(item => item.Key.Equals(arguments[0])),
            nameof(IMediaService.GetPagedChildren) => Page(item => item.ParentId == (int)arguments[0]!, arguments),

            // Like Umbraco, the descendants of the root are all items, including the recycle bin.
            nameof(IMediaService.GetPagedDescendants) => Page(
                item => (int)arguments[0]! == Root || item.Path.Contains($",{arguments[0]},"), arguments),
            _ => throw new NotSupportedException(method.Name),
        });

        public IMediaService Service { get; }

        public IMedia Add(string name, IMediaType type, IMedia? parent, int parentId, DateTime updated)
        {
            int id = 1000 + _items.Count;
            string parentPath = parent?.Path ?? (parentId == RecycleBin ? "-1,-21" : "-1");
            var media = new MediaItem(name, parent?.Id ?? parentId, type)
            {
                Id = id,
                Key = Guid.NewGuid(),
                Path = $"{parentPath},{id}",
                CreateDate = updated,
                UpdateDate = updated,
            };
            if (parentId == RecycleBin)
            {
                typeof(ContentBase).GetProperty(nameof(ContentBase.Trashed))!.SetValue(media, true);
            }

            _items.Add(media);
            return media;
        }

        private IEnumerable<IMedia> Page(Func<IMedia, bool> filter, object?[] arguments)
        {
            List<IMedia> matches = _items.Where(filter).ToList();
            arguments[3] = (long)matches.Count;
            return matches.Skip((int)((long)arguments[1]! * (int)arguments[2]!)).Take((int)arguments[2]!).ToList();
        }

        private static MediaType CreateFileType()
        {
            var type = new MediaType(ShortStringHelper, Root) { Alias = "File", Name = "File" };
            foreach (string alias in new[] { "umbracoFile", "umbracoBytes" })
            {
                type.AddPropertyType(new PropertyType(ShortStringHelper, "Umbraco.UploadField", ValueStorageType.Ntext, alias) { Name = alias });
            }

            return type;
        }
    }

    /// <summary>Implements a large Umbraco interface with one function; out parameters are set through the arguments.</summary>
    public class Fake<T> : DispatchProxy
        where T : class
    {
        private Func<MethodInfo, object?[], object?> _handle = null!;

        public static T Create(Func<MethodInfo, object?[], object?> handle)
        {
            T proxy = Create<T, Fake<T>>();
            ((Fake<T>)(object)proxy)._handle = handle;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => _handle(targetMethod!, args ?? []);
    }
}
