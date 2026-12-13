namespace Umbraco.Community.DocumentHub.Api.Models;

/// <summary>
/// The metadata of a document.
/// </summary>
public sealed class DocumentResponseModel
{
    /// <summary>The opaque document ID, unique within its collection.</summary>
    public required string Id { get; init; }

    /// <summary>The file name including extension.</summary>
    public required string FileName { get; init; }

    /// <summary>The name shown to users.</summary>
    public required string DisplayName { get; init; }

    /// <summary>The MIME type of the content.</summary>
    public required string MimeType { get; init; }

    /// <summary>The size in bytes, when known.</summary>
    public long? Size { get; init; }

    /// <summary>When the document was created, when known.</summary>
    public DateTimeOffset? Created { get; init; }

    /// <summary>When the document was last modified, when known.</summary>
    public DateTimeOffset? Modified { get; init; }

    /// <summary>A link to the document at its source, when available. Only http and https links are returned.</summary>
    public string? SourceUrl { get; init; }
}
