using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Services;

/// <summary>
/// Reads the configured document collections and their documents through the registered document sources.
/// </summary>
public interface IDocumentHubService
{
    /// <summary>
    /// Gets the validated DocumentHub configuration.
    /// </summary>
    /// <returns>The configuration.</returns>
    /// <exception cref="Microsoft.Extensions.Options.OptionsValidationException">The configuration is invalid.</exception>
    DocumentHubOptions GetConfiguration();

    /// <summary>
    /// Lists the documents of a collection, filtered and sorted by the query. Sorting falls back to the collection's
    /// default sort order and is deterministic: documents without a value for the sort field come last.
    /// </summary>
    /// <param name="collectionAlias">The alias of the collection.</param>
    /// <param name="query">The filter and sort order; <c>null</c> lists all documents in the default order.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The documents, or <c>null</c> when no collection with the alias is configured.</returns>
    Task<IReadOnlyList<DocumentMetadata>?> GetDocumentsAsync(
        string collectionAlias,
        DocumentListQuery? query = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the content of a document within a collection.
    /// </summary>
    /// <param name="collectionAlias">The alias of the collection.</param>
    /// <param name="documentId">The opaque document ID. Only resolved within the given collection.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The content, or <c>null</c> when the collection or document does not exist.</returns>
    Task<DocumentContent?> GetContentAsync(string collectionAlias, string documentId, CancellationToken cancellationToken = default);
}
