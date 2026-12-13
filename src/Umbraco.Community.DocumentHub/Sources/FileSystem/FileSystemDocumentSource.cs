using Microsoft.Extensions.Hosting;

namespace Umbraco.Community.DocumentHub.Sources.FileSystem;

/// <summary>
/// Serves documents from a directory on the local file system.
/// </summary>
/// <remarks>
/// Document IDs are paths relative to the configured root, using <c>/</c> as separator. Requested IDs are treated as untrusted:
/// absolute paths, traversal segments, hidden files and symbolic links that resolve outside the root are rejected.
/// </remarks>
public sealed class FileSystemDocumentSource : IDocumentSource
{
    /// <summary>
    /// The alias of this source.
    /// </summary>
    public const string SourceAlias = "fileSystem";

    private const int MaxRecursionDepth = 32;

    private readonly IHostEnvironment _hostEnvironment;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSystemDocumentSource"/> class.
    /// </summary>
    /// <param name="hostEnvironment">The host environment, used to resolve relative paths against the content root.</param>
    public FileSystemDocumentSource(IHostEnvironment hostEnvironment) => _hostEnvironment = hostEnvironment;

    /// <inheritdoc />
    public string Alias => SourceAlias;

    /// <inheritdoc />
    public Task<IReadOnlyList<DocumentMetadata>> GetDocumentsAsync(DocumentSourceContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        (string root, FileSystemDocumentSourceSettings settings) = ResolveRoot(context);

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = settings.IncludeSubdirectories,
            MaxRecursionDepth = MaxRecursionDepth,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
        };

        var documents = new List<DocumentMetadata>();
        foreach (string path in Directory.EnumerateFiles(root, "*", options))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var file = new FileInfo(path);
            string relativePath = Path.GetRelativePath(root, file.FullName);
            if (!context.IsAllowedFileExtension(file.Name)
                || HasHiddenSegment(relativePath)
                || !IsWithinRoot(root, file.FullName))
            {
                continue;
            }

            documents.Add(CreateMetadata(file, ToDocumentId(relativePath)));
        }

        return Task.FromResult<IReadOnlyList<DocumentMetadata>>(documents);
    }

    /// <inheritdoc />
    public Task<DocumentContent?> GetContentAsync(DocumentSourceContext context, string documentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        (string root, FileSystemDocumentSourceSettings settings) = ResolveRoot(context);

        if (!TryGetRelativePath(documentId, settings.IncludeSubdirectories, out string? relativePath)
            || !context.IsAllowedFileExtension(relativePath))
        {
            return Task.FromResult<DocumentContent?>(null);
        }

        string fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        var file = new FileInfo(fullPath);
        if (!IsInside(root, fullPath)
            || !file.Exists
            || (file.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0
            || !IsWithinRoot(root, fullPath))
        {
            return Task.FromResult<DocumentContent?>(null);
        }

        var stream = new FileStream(
            fullPath,
            new FileStreamOptions
            {
                Mode = FileMode.Open,
                Access = FileAccess.Read,
                Share = FileShare.Read,
                Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
            });

        return Task.FromResult<DocumentContent?>(new DocumentContent(CreateMetadata(file, ToDocumentId(relativePath)), stream));
    }

    private (string Root, FileSystemDocumentSourceSettings Settings) ResolveRoot(DocumentSourceContext context)
    {
        FileSystemDocumentSourceSettings settings = context.GetSettings<FileSystemDocumentSourceSettings>();
        if (string.IsNullOrWhiteSpace(settings.Path))
        {
            throw new DocumentSourceException($"Collection '{context.CollectionAlias}' has no Settings:Path for the {SourceAlias} source.");
        }

        string configured = Path.GetFullPath(Path.Combine(_hostEnvironment.ContentRootPath, settings.Path));
        var directory = new DirectoryInfo(configured);
        if (!directory.Exists)
        {
            throw new DocumentSourceException($"The directory '{configured}' of collection '{context.CollectionAlias}' does not exist.");
        }

        // Compare against the real location when the root itself is a link, so links inside it are checked consistently.
        string root = directory.ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? directory.FullName;
        return (Path.TrimEndingDirectorySeparator(root), settings);
    }

    /// <summary>
    /// Validates an untrusted document ID and converts it to a relative path.
    /// </summary>
    internal static bool TryGetRelativePath(string? documentId, bool includeSubdirectories, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? relativePath)
    {
        relativePath = null;

        if (string.IsNullOrWhiteSpace(documentId)
            || documentId.Contains('\\')
            || documentId.Contains(':')
            || documentId.Contains('\0')
            || documentId.StartsWith('/')
            || Path.IsPathRooted(documentId))
        {
            return false;
        }

        string[] segments = documentId.Split('/');
        if ((!includeSubdirectories && segments.Length > 1)
            || segments.Any(segment => segment.Length == 0
                || segment.StartsWith('.')
                || segment != segment.Trim()
                || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
        {
            return false;
        }

        relativePath = Path.Combine(segments);
        return true;
    }

    private static bool HasHiddenSegment(string relativePath)
        => relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(segment => segment.StartsWith('.'));

    /// <summary>
    /// Checks that a path, and every symbolic link on the way to it, stays inside the root.
    /// </summary>
    private static bool IsWithinRoot(string root, string fullPath)
    {
        if (!IsInside(root, fullPath))
        {
            return false;
        }

        string current = root;
        foreach (string segment in Path.GetRelativePath(root, fullPath).Split(Path.DirectorySeparatorChar))
        {
            current = Path.Combine(current, segment);

            FileSystemInfo info = Directory.Exists(current) ? new DirectoryInfo(current) : new FileInfo(current);
            if (info.LinkTarget is null)
            {
                continue;
            }

            FileSystemInfo? target;
            try
            {
                target = info.ResolveLinkTarget(returnFinalTarget: true);
            }
            catch (IOException)
            {
                return false;
            }

            if (target is null || !IsInside(root, Path.GetFullPath(target.FullName)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsInside(string root, string fullPath)
    {
        StringComparison comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        return fullPath.StartsWith(root + Path.DirectorySeparatorChar, comparison);
    }

    private static string ToDocumentId(string relativePath) => relativePath.Replace(Path.DirectorySeparatorChar, '/');

    private static DocumentMetadata CreateMetadata(FileInfo file, string documentId) => new()
    {
        Id = documentId,
        FileName = file.Name,
        DisplayName = Path.GetFileNameWithoutExtension(file.Name),
        MimeType = DocumentMimeTypes.GetMimeType(file.Name),
        Size = file.Length,
        Created = new DateTimeOffset(file.CreationTimeUtc, TimeSpan.Zero),
        Modified = new DateTimeOffset(file.LastWriteTimeUtc, TimeSpan.Zero),
    };
}
