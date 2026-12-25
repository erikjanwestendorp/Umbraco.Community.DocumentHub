using Microsoft.Extensions.Options;
using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Services;

/// <summary>
/// Default <see cref="IDocumentHubService"/>: resolves the collection from configuration and its source from the registry.
/// </summary>
internal sealed class DocumentHubService : IDocumentHubService
{
    private readonly IOptionsMonitor<DocumentHubOptions> _options;
    private readonly IDocumentSourceRegistry _sourceRegistry;

    public DocumentHubService(IOptionsMonitor<DocumentHubOptions> options, IDocumentSourceRegistry sourceRegistry)
    {
        _options = options;
        _sourceRegistry = sourceRegistry;
    }

    public DocumentHubOptions GetConfiguration() => _options.CurrentValue;

    public async Task<IReadOnlyList<DocumentMetadata>?> GetDocumentsAsync(
        string collectionAlias,
        DocumentListQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        if (!TryResolve(collectionAlias, out DocumentCollectionOptions? collection, out IDocumentSource? source))
        {
            return null;
        }

        IReadOnlyList<DocumentMetadata> documents = await source.GetDocumentsAsync(DocumentSourceContext.From(collection), cancellationToken);
        return DocumentSorter.Sort(
            DocumentFilter.Apply(documents, query?.Filter),
            query?.SortBy ?? collection.SortBy,
            query?.SortDirection ?? collection.SortDirection);
    }

    public async Task<DocumentContent?> GetContentAsync(string collectionAlias, string documentId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(documentId)
            || !TryResolve(collectionAlias, out DocumentCollectionOptions? collection, out IDocumentSource? source))
        {
            return null;
        }

        return await source.GetContentAsync(DocumentSourceContext.From(collection), documentId, cancellationToken);
    }

    private bool TryResolve(
        string collectionAlias,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out DocumentCollectionOptions? collection,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IDocumentSource? source)
    {
        source = null;
        collection = GetConfiguration().Collections
            .FirstOrDefault(candidate => string.Equals(candidate.Alias, collectionAlias, StringComparison.OrdinalIgnoreCase));

        // The configuration is validated, so the source exists; the check keeps this safe if validation is bypassed.
        return collection is not null && _sourceRegistry.TryGetSource(collection.Source, out source);
    }
}
