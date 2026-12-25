using System.Text;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Tests.TestDoubles;

/// <summary>
/// A source that serves an in-memory set of documents per collection and records the contexts it was called with.
/// </summary>
internal sealed class RecordingDocumentSource(string alias) : IDocumentSource
{
    public Dictionary<string, List<DocumentMetadata>> DocumentsByCollection { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<DocumentSourceContext> Contexts { get; } = [];

    public Exception? ThrowOnAccess { get; set; }

    /// <summary>Creates the content stream of a document; defaults to a seekable stream with "content of {id}".</summary>
    public Func<DocumentMetadata, Stream>? StreamFactory { get; set; }

    public string Alias { get; } = alias;

    public Task<IReadOnlyList<DocumentMetadata>> GetDocumentsAsync(DocumentSourceContext context, CancellationToken cancellationToken = default)
    {
        Record(context);
        return Task.FromResult<IReadOnlyList<DocumentMetadata>>(DocumentsByCollection.GetValueOrDefault(context.CollectionAlias) ?? []);
    }

    public Task<DocumentContent?> GetContentAsync(DocumentSourceContext context, string documentId, CancellationToken cancellationToken = default)
    {
        Record(context);
        DocumentMetadata? document = DocumentsByCollection.GetValueOrDefault(context.CollectionAlias)?.FirstOrDefault(candidate => candidate.Id == documentId);
        Stream? stream = document is null
            ? null
            : StreamFactory?.Invoke(document) ?? new MemoryStream(Encoding.UTF8.GetBytes("content of " + document.Id));
        return Task.FromResult(document is null ? null : new DocumentContent(document, stream!));
    }

    public static DocumentMetadata Document(string id, DateTimeOffset? modified = null, string? displayName = null, Uri? sourceUrl = null) => new()
    {
        Id = id,
        FileName = id,
        DisplayName = displayName ?? Path.GetFileNameWithoutExtension(id),
        MimeType = DocumentMimeTypes.GetMimeType(id),
        Modified = modified,
        SourceUrl = sourceUrl,
    };

    private void Record(DocumentSourceContext context)
    {
        Contexts.Add(context);
        if (ThrowOnAccess is not null)
        {
            throw ThrowOnAccess;
        }
    }
}
