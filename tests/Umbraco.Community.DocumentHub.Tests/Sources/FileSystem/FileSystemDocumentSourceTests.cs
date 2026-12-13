using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Sources.FileSystem;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Sources.FileSystem;

[TestFixture]
public class FileSystemDocumentSourceTests
{
    private string _contentRoot = null!;
    private string _documents = null!;
    private string _outside = null!;
    private FileSystemDocumentSource _source = null!;

    [SetUp]
    public void SetUp()
    {
        _contentRoot = Directory.CreateTempSubdirectory("documenthub-tests-").FullName;
        _documents = Directory.CreateDirectory(Path.Combine(_contentRoot, "Documentation", "UserGuides")).FullName;
        _outside = Directory.CreateDirectory(Path.Combine(_contentRoot, "Outside")).FullName;

        File.WriteAllText(Path.Combine(_documents, "getting-started.md"), "# Getting started");
        File.WriteAllBytes(Path.Combine(_documents, "manual.pdf"), [0x25, 0x50, 0x44, 0x46]);
        File.WriteAllText(Path.Combine(_documents, "notes.txt"), "not allowed");
        File.WriteAllText(Path.Combine(_documents, ".hidden.md"), "hidden");
        Directory.CreateDirectory(Path.Combine(_documents, "advanced"));
        File.WriteAllText(Path.Combine(_documents, "advanced", "deep-dive.md"), "# Deep dive");
        Directory.CreateDirectory(Path.Combine(_documents, ".git"));
        File.WriteAllText(Path.Combine(_documents, ".git", "config.md"), "secret");
        File.WriteAllText(Path.Combine(_outside, "secret.md"), "secret");

        _source = new FileSystemDocumentSource(new FakeHostEnvironment(_contentRoot));
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_contentRoot, recursive: true);

    [Test]
    public async Task GetDocumentsAsync_ListsAllowedFilesInRoot()
    {
        IReadOnlyList<DocumentMetadata> documents = await _source.GetDocumentsAsync(Context());

        Assert.That(documents.Select(document => document.Id), Is.EquivalentTo(new[] { "getting-started.md", "manual.pdf" }));

        DocumentMetadata markdown = documents.Single(document => document.Id == "getting-started.md");
        Assert.Multiple(() =>
        {
            Assert.That(markdown.FileName, Is.EqualTo("getting-started.md"));
            Assert.That(markdown.DisplayName, Is.EqualTo("getting-started"));
            Assert.That(markdown.MimeType, Is.EqualTo(DocumentMimeTypes.Markdown));
            Assert.That(markdown.Size, Is.EqualTo(17));
            Assert.That(markdown.Modified, Is.Not.Null);
            Assert.That(markdown.SourceUrl, Is.Null);
        });
    }

    [Test]
    public async Task GetDocumentsAsync_IncludesSubdirectories_WhenEnabled_UsingForwardSlashIds()
    {
        IReadOnlyList<DocumentMetadata> documents = await _source.GetDocumentsAsync(Context(includeSubdirectories: true));

        Assert.That(documents.Select(document => document.Id), Is.EquivalentTo(new[] { "getting-started.md", "manual.pdf", "advanced/deep-dive.md" }));
    }

    [Test]
    public async Task GetDocumentsAsync_ResolvesAbsolutePath()
    {
        IReadOnlyList<DocumentMetadata> documents = await _source.GetDocumentsAsync(Context(path: _documents));

        Assert.That(documents, Has.Count.EqualTo(2));
    }

    [Test]
    public void GetDocumentsAsync_Throws_WhenPathIsMissing()
    {
        var context = new DocumentSourceContext("guides", new Dictionary<string, string?>(), [".md"]);

        Assert.ThrowsAsync<DocumentSourceException>(() => _source.GetDocumentsAsync(context));
    }

    [Test]
    public void GetDocumentsAsync_Throws_WhenDirectoryDoesNotExist()
    {
        Assert.ThrowsAsync<DocumentSourceException>(() => _source.GetDocumentsAsync(Context(path: "Documentation/Missing")));
    }

    [Test]
    public void GetDocumentsAsync_HonoursCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.CatchAsync<OperationCanceledException>(() => _source.GetDocumentsAsync(Context(), cancellation.Token));
    }

    [Test]
    public async Task GetContentAsync_ReturnsContentAndMetadata()
    {
        await using DocumentContent? content = await _source.GetContentAsync(Context(), "getting-started.md");

        Assert.That(content, Is.Not.Null);
        using var reader = new StreamReader(content!.Content);
        Assert.Multiple(async () =>
        {
            Assert.That(await reader.ReadToEndAsync(), Is.EqualTo("# Getting started"));
            Assert.That(content.Metadata.Id, Is.EqualTo("getting-started.md"));
            Assert.That(content.Metadata.MimeType, Is.EqualTo(DocumentMimeTypes.Markdown));
        });
    }

    [Test]
    public async Task GetContentAsync_ReturnsBinaryContent()
    {
        await using DocumentContent? content = await _source.GetContentAsync(Context(), "manual.pdf");

        using var buffer = new MemoryStream();
        await content!.Content.CopyToAsync(buffer);
        Assert.Multiple(() =>
        {
            Assert.That(buffer.ToArray(), Is.EqualTo(new byte[] { 0x25, 0x50, 0x44, 0x46 }));
            Assert.That(content.Metadata.MimeType, Is.EqualTo(DocumentMimeTypes.Pdf));
        });
    }

    [Test]
    public async Task GetContentAsync_ReturnsNestedDocument_WhenSubdirectoriesEnabled()
    {
        await using DocumentContent? content = await _source.GetContentAsync(Context(includeSubdirectories: true), "advanced/deep-dive.md");

        Assert.That(content?.Metadata.Id, Is.EqualTo("advanced/deep-dive.md"));
    }

    [TestCase("advanced/deep-dive.md", false, Description = "Subdirectories disabled")]
    [TestCase("notes.txt", false, Description = "Extension not allowed")]
    [TestCase("missing.md", false, Description = "Does not exist")]
    [TestCase(".hidden.md", false, Description = "Hidden file")]
    [TestCase(".git/config.md", true, Description = "Hidden directory")]
    [TestCase("../../Outside/secret.md", true, Description = "Traversal")]
    [TestCase("advanced/../../../Outside/secret.md", true, Description = "Traversal via subdirectory")]
    [TestCase("advanced/./deep-dive.md", true, Description = "Dot segment")]
    [TestCase("..\\..\\Outside\\secret.md", true, Description = "Backslash traversal")]
    [TestCase("/etc/passwd.md", true, Description = "Rooted path")]
    [TestCase("C:/Windows/win.md", true, Description = "Drive path")]
    [TestCase("advanced//deep-dive.md", true, Description = "Empty segment")]
    [TestCase("getting-started.md ", false, Description = "Trailing whitespace")]
    [TestCase("", false, Description = "Empty")]
    public async Task GetContentAsync_ReturnsNull_ForRejectedIds(string documentId, bool includeSubdirectories)
    {
        DocumentContent? content = await _source.GetContentAsync(Context(includeSubdirectories: includeSubdirectories), documentId);

        Assert.That(content, Is.Null);
    }

    [Test]
    public async Task GetContentAsync_ReturnsNull_ForAbsolutePathToExistingFile()
    {
        string absolute = Path.Combine(_outside, "secret.md");

        DocumentContent? content = await _source.GetContentAsync(Context(includeSubdirectories: true), absolute);

        Assert.That(content, Is.Null);
    }

    [Test]
    public async Task SymbolicLinks_OutsideRoot_AreNotListedOrServed()
    {
        CreateSymbolicLinkOrIgnore(() => File.CreateSymbolicLink(Path.Combine(_documents, "escape.md"), Path.Combine(_outside, "secret.md")));
        CreateSymbolicLinkOrIgnore(() => Directory.CreateSymbolicLink(Path.Combine(_documents, "linked"), _outside));

        DocumentSourceContext context = Context(includeSubdirectories: true);
        IReadOnlyList<DocumentMetadata> documents = await _source.GetDocumentsAsync(context);

        Assert.Multiple(async () =>
        {
            Assert.That(documents.Select(document => document.Id), Has.None.EqualTo("escape.md").And.None.EqualTo("linked/secret.md"));
            Assert.That(await _source.GetContentAsync(context, "escape.md"), Is.Null);
            Assert.That(await _source.GetContentAsync(context, "linked/secret.md"), Is.Null);
        });
    }

    [Test]
    public async Task SymbolicLinks_InsideRoot_AreServed()
    {
        CreateSymbolicLinkOrIgnore(() => File.CreateSymbolicLink(Path.Combine(_documents, "alias.md"), Path.Combine(_documents, "getting-started.md")));

        await using DocumentContent? content = await _source.GetContentAsync(Context(), "alias.md");

        Assert.That(content, Is.Not.Null);
    }

    [Test]
    public async Task DirectoryJunction_OutsideRoot_IsNotListedOrServed()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Ignore("Directory junctions are Windows-only.");
        }

        string junction = Path.Combine(_documents, "junction");
        using (var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe")
        {
            ArgumentList = { "/c", "mklink", "/J", junction, _outside },
            RedirectStandardOutput = true,
            UseShellExecute = false,
        })!)
        {
            await process.WaitForExitAsync();
            Assume.That(process.ExitCode, Is.Zero, "Could not create a directory junction.");
        }

        DocumentSourceContext context = Context(includeSubdirectories: true);
        IReadOnlyList<DocumentMetadata> documents = await _source.GetDocumentsAsync(context);

        Assert.Multiple(async () =>
        {
            Assert.That(documents.Select(document => document.Id), Has.None.EqualTo("junction/secret.md"));
            Assert.That(await _source.GetContentAsync(context, "junction/secret.md"), Is.Null);
        });

        Directory.Delete(junction);
    }

    private static void CreateSymbolicLinkOrIgnore(Action create)
    {
        try
        {
            create();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Assert.Ignore($"Creating symbolic links is not permitted in this environment: {exception.Message}");
        }
    }

    private static DocumentSourceContext Context(string path = "Documentation/UserGuides", bool includeSubdirectories = false)
        => new(
            "userGuides",
            new Dictionary<string, string?>
            {
                ["Path"] = path,
                ["IncludeSubdirectories"] = includeSubdirectories.ToString(),
            },
            [".md", ".pdf"]);
}
