namespace Umbraco.Community.DocumentHub.Services;

/// <summary>
/// Thrown when a document is larger than the configured maximum file size of its collection.
/// </summary>
public sealed class DocumentTooLargeException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentTooLargeException"/> class.
    /// </summary>
    /// <param name="maxFileSize">The maximum file size in bytes.</param>
    public DocumentTooLargeException(long maxFileSize)
        : base($"The document is larger than the maximum file size of {maxFileSize} bytes.")
        => MaxFileSize = maxFileSize;

    /// <summary>The maximum file size in bytes.</summary>
    public long MaxFileSize { get; }
}
