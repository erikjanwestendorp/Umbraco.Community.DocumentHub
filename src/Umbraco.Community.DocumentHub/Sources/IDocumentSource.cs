namespace Umbraco.Community.DocumentHub.Sources;

/// <summary>
/// Provides documents for a document collection, for example from a Git repository or the local file system.
/// </summary>
/// <remarks>
/// A source only lists and retrieves documents. It knows nothing about how documents are rendered:
/// viewers work on the normalized <see cref="DocumentMetadata"/> and the raw content stream.
/// Implementations are registered as singletons and must be thread-safe.
/// </remarks>
public interface IDocumentSource
{
    /// <summary>
    /// The alias the source is registered with and that collections refer to in configuration, for example <c>fileSystem</c>.
    /// </summary>
    string Alias { get; }

    /// <summary>
    /// Lists the documents of a collection.
    /// </summary>
    /// <param name="context">The collection the documents are requested for, including its source settings.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The metadata of the documents in the collection, filtered by the collection's allowed file extensions.</returns>
    Task<IReadOnlyList<DocumentMetadata>> GetDocumentsAsync(DocumentSourceContext context, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the content of a single document.
    /// </summary>
    /// <param name="context">The collection the document belongs to, including its source settings.</param>
    /// <param name="documentId">The opaque document ID, as returned by <see cref="GetDocumentsAsync"/>. Treat it as untrusted input.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The document content, or <c>null</c> when the document does not exist within the collection.</returns>
    Task<DocumentContent?> GetContentAsync(DocumentSourceContext context, string documentId, CancellationToken cancellationToken = default);
}
