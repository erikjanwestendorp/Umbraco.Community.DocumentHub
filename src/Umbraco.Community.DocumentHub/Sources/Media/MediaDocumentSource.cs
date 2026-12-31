using System.Globalization;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;
using UmbracoConstants = Umbraco.Cms.Core.Constants;

namespace Umbraco.Community.DocumentHub.Sources.Media;

/// <summary>
/// Serves documents from the Media section of Umbraco.
/// </summary>
/// <remarks>
/// <para>
/// Document IDs are the keys of the media items. Requested IDs are treated as untrusted: only items inside the configured
/// folder, outside the recycle bin and with an allowed extension are served.
/// </para>
/// <para>
/// Files are only read through Umbraco's media file system, so this works with every storage provider that replaces it,
/// such as Azure Blob Storage. Listing uses the media items only and does not access the storage.
/// </para>
/// </remarks>
public sealed class MediaDocumentSource : IDocumentSource
{
    /// <summary>The alias of this source.</summary>
    public const string SourceAlias = "media";

    internal const int PageSize = 500;

    private readonly IMediaService _mediaService;
    private readonly MediaFileManager _mediaFileManager;
    private readonly MediaUrlGeneratorCollection _mediaUrlGenerators;

    /// <summary>
    /// Initializes a new instance of the <see cref="MediaDocumentSource"/> class.
    /// </summary>
    /// <param name="mediaService">Reads the media items.</param>
    /// <param name="mediaFileManager">Gives the media file system of the site.</param>
    /// <param name="mediaUrlGenerators">Read the file path from the value of the file property.</param>
    public MediaDocumentSource(IMediaService mediaService, MediaFileManager mediaFileManager, MediaUrlGeneratorCollection mediaUrlGenerators)
    {
        _mediaService = mediaService;
        _mediaFileManager = mediaFileManager;
        _mediaUrlGenerators = mediaUrlGenerators;
    }

    /// <inheritdoc />
    public string Alias => SourceAlias;

    /// <inheritdoc />
    public Task<IReadOnlyList<DocumentMetadata>> GetDocumentsAsync(DocumentSourceContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        Scope scope = ResolveScope(context);

        var documents = new List<DocumentMetadata>();
        long total;
        long pageIndex = 0;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();

            IEnumerable<IMedia> page = scope.IncludeSubdirectories
                ? _mediaService.GetPagedDescendants(scope.FolderId, pageIndex, PageSize, out total)
                : _mediaService.GetPagedChildren(scope.FolderId, pageIndex, PageSize, out total);

            foreach (IMedia media in page)
            {
                // The descendants of the root include the recycle bin.
                if (scope.Contains(media) && TryGetFile(context, media, out string path))
                {
                    documents.Add(CreateMetadata(media, path));
                }
            }
        }
        while (++pageIndex * PageSize < total);

        return Task.FromResult<IReadOnlyList<DocumentMetadata>>(documents);
    }

    /// <inheritdoc />
    public Task<DocumentContent?> GetContentAsync(DocumentSourceContext context, string documentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        Scope scope = ResolveScope(context);

        if (!Guid.TryParseExact(documentId, "D", out Guid key)
            || _mediaService.GetById(key) is not { } media
            || !scope.Contains(media)
            || !TryGetFile(context, media, out string path))
        {
            return Task.FromResult<DocumentContent?>(null);
        }

        IFileSystem fileSystem = _mediaFileManager.FileSystem;
        string relativePath = fileSystem.GetRelativePath(path);
        if (!fileSystem.FileExists(relativePath))
        {
            return Task.FromResult<DocumentContent?>(null);
        }

        return Task.FromResult<DocumentContent?>(new DocumentContent(CreateMetadata(media, path), fileSystem.OpenFile(relativePath)));
    }

    private Scope ResolveScope(DocumentSourceContext context)
    {
        MediaDocumentSourceSettings settings = context.GetSettings<MediaDocumentSourceSettings>();
        if (string.IsNullOrWhiteSpace(settings.Folder))
        {
            return new Scope(UmbracoConstants.System.Root, settings.IncludeSubdirectories);
        }

        if (!Guid.TryParse(settings.Folder.Trim(), out Guid key))
        {
            throw new DocumentSourceException($"Collection '{context.CollectionAlias}' has an invalid Settings:Folder: use the key (GUID) of a media folder.");
        }

        IMedia? folder = _mediaService.GetById(key);
        if (folder is null || folder.Trashed)
        {
            throw new DocumentSourceException($"The media folder '{key}' of collection '{context.CollectionAlias}' does not exist or is in the recycle bin.");
        }

        // Folders can have any media type, so recognize them by what they lack: a file.
        if (folder.HasProperty(UmbracoConstants.Conventions.Media.File))
        {
            throw new DocumentSourceException($"The media item '{key}' of collection '{context.CollectionAlias}' is a file, not a folder.");
        }

        return new Scope(folder.Id, settings.IncludeSubdirectories);
    }

    /// <summary>Gets the path or URL of the file, when the item has one with an allowed extension.</summary>
    private bool TryGetFile(DocumentSourceContext context, IMedia media, out string path)
    {
        path = string.Empty;
        if (!media.HasProperty(UmbracoConstants.Conventions.Media.File)
            || !media.TryGetMediaPath(UmbracoConstants.Conventions.Media.File, _mediaUrlGenerators, out string? mediaPath)
            || string.IsNullOrWhiteSpace(mediaPath)
            || !context.IsAllowedFileExtension(mediaPath))
        {
            return false;
        }

        path = mediaPath;
        return true;
    }

    private static DocumentMetadata CreateMetadata(IMedia media, string path)
    {
        string fileName = path[(path.LastIndexOf('/') + 1)..];
        DateTimeOffset modified = ToUtc(media.UpdateDate);
        return new DocumentMetadata
        {
            Id = media.Key.ToString("D"),
            FileName = fileName,
            DisplayName = string.IsNullOrWhiteSpace(media.Name) ? Path.GetFileNameWithoutExtension(fileName) : media.Name,
            MimeType = DocumentMimeTypes.GetMimeType(fileName),
            Size = GetSize(media),
            Created = ToUtc(media.CreateDate),
            Modified = modified,
            Version = string.Create(CultureInfo.InvariantCulture, $"{media.Key:N}-{modified.UtcTicks:x}"),
        };
    }

    private static long? GetSize(IMedia media)
        => media.HasProperty(UmbracoConstants.Conventions.Media.Bytes)
            && long.TryParse(
                Convert.ToString(media.GetValue(UmbracoConstants.Conventions.Media.Bytes), CultureInfo.InvariantCulture),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out long size)
                ? size
                : null;

    /// <summary>Umbraco stores dates in UTC; a date without a kind is therefore UTC too.</summary>
    private static DateTimeOffset ToUtc(DateTime date)
        => new(date.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(date, DateTimeKind.Utc) : date.ToUniversalTime());

    /// <summary>The part of the media tree a collection covers.</summary>
    private sealed record Scope(int FolderId, bool IncludeSubdirectories)
    {
        public bool Contains(IMedia media)
        {
            if (media.Trashed)
            {
                return false;
            }

            // The path holds the IDs from the root (-1) to the item itself, such as "-1,1050,1062".
            return IncludeSubdirectories
                ? media.Id != FolderId && media.Path.Split(',').Contains(FolderId.ToString(CultureInfo.InvariantCulture))
                : media.ParentId == FolderId;
        }
    }
}
