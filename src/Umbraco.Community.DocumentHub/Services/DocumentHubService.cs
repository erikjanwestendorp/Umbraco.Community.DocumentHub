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
    private readonly DocumentListCache _cache;

    public DocumentHubService(IOptionsMonitor<DocumentHubOptions> options, IDocumentSourceRegistry sourceRegistry, DocumentListCache cache)
    {
        _options = options;
        _sourceRegistry = sourceRegistry;
        _cache = cache;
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

        IReadOnlyList<DocumentMetadata> documents = await _cache.GetOrLoadAsync(
            collection,
            GetConfiguration().CacheDuration,
            token => CallSourceAsync(collection, source, () => source.GetDocumentsAsync(DocumentSourceContext.From(collection), token), token),
            cancellationToken);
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

        DocumentContent? content = await CallSourceAsync(
            collection,
            source,
            () => source.GetContentAsync(DocumentSourceContext.From(collection), documentId, cancellationToken),
            cancellationToken);
        if (content is null)
        {
            return null;
        }

        long maxFileSize = collection.MaxFileSize ?? GetConfiguration().MaxFileSize;
        bool canMeasure = content.Content.CanSeek;
        if (content.Metadata.Size > maxFileSize || (canMeasure && content.Content.Length > maxFileSize))
        {
            await content.DisposeAsync();
            throw new DocumentTooLargeException(maxFileSize);
        }

        // A seekable stream keeps range requests and Content-Length working; any other stream is cut off at the limit,
        // which also guards sources that report no size or a wrong one.
        return canMeasure ? content : new DocumentContent(content.Metadata, new MaxLengthStream(content.Content, maxFileSize));
    }

    /// <summary>
    /// Calls a source, turning unexpected failures (e.g. network errors) into <see cref="DocumentSourceException"/>, so they
    /// are reported as a failing source without details. Cancellation is passed on unchanged.
    /// </summary>
    private static async Task<T> CallSourceAsync<T>(
        DocumentCollectionOptions collection,
        IDocumentSource source,
        Func<Task<T>> call,
        CancellationToken cancellationToken)
    {
        try
        {
            return await call();
        }
        catch (Exception exception) when (exception is not DocumentSourceException
            && !(exception is OperationCanceledException && cancellationToken.IsCancellationRequested))
        {
            throw new DocumentSourceException($"Source '{source.Alias}' failed for collection '{collection.Alias}'.", exception);
        }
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
