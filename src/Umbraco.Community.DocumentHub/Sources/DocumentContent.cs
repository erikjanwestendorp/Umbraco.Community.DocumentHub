namespace Umbraco.Community.DocumentHub.Sources;

/// <summary>
/// The content of a document together with its metadata. The caller owns and must dispose the instance.
/// </summary>
public sealed class DocumentContent : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentContent"/> class.
    /// </summary>
    /// <param name="metadata">The metadata of the document.</param>
    /// <param name="content">The raw (binary) content. Ownership passes to this instance.</param>
    public DocumentContent(DocumentMetadata metadata, Stream content)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(content);

        Metadata = metadata;
        Content = content;
    }

    /// <summary>
    /// The metadata of the document.
    /// </summary>
    public DocumentMetadata Metadata { get; }

    /// <summary>
    /// The raw content of the document.
    /// </summary>
    public Stream Content { get; }

    /// <inheritdoc />
    public void Dispose() => Content.Dispose();

    /// <inheritdoc />
    public ValueTask DisposeAsync() => Content.DisposeAsync();
}
