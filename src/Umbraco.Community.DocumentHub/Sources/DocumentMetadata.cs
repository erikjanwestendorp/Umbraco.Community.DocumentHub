namespace Umbraco.Community.DocumentHub.Sources;

/// <summary>
/// Normalized, source-independent metadata of a document.
/// </summary>
public sealed record DocumentMetadata
{
    /// <summary>
    /// The opaque ID of the document, unique and stable within its collection. Only the source that issued it can interpret it.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The file name including extension, for example <c>release-1.2.0.md</c>.
    /// </summary>
    public required string FileName { get; init; }

    /// <summary>
    /// The name shown to users.
    /// </summary>
    public required string DisplayName { get; init; }

    /// <summary>
    /// The MIME type of the content, for example <c>text/markdown</c>.
    /// </summary>
    public required string MimeType { get; init; }

    /// <summary>
    /// The size of the content in bytes, when known.
    /// </summary>
    public long? Size { get; init; }

    /// <summary>
    /// When the document was created, when known.
    /// </summary>
    public DateTimeOffset? Created { get; init; }

    /// <summary>
    /// When the document was last modified, when known.
    /// </summary>
    public DateTimeOffset? Modified { get; init; }

    /// <summary>
    /// A link to the document at its source, for example in the Azure DevOps web UI, when available.
    /// </summary>
    public Uri? SourceUrl { get; init; }

    /// <summary>
    /// An opaque value that changes whenever the content changes, such as a Git blob ID, when available. Used to validate
    /// cached content in the browser.
    /// </summary>
    public string? Version { get; init; }
}
