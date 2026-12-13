using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Tests.TestDoubles;

internal class FakeDocumentSource(string alias) : IDocumentSource
{
    public string Alias { get; } = alias;

    public Task<IReadOnlyList<DocumentMetadata>> GetDocumentsAsync(DocumentSourceContext context, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<DocumentMetadata>>([]);

    public Task<DocumentContent?> GetContentAsync(DocumentSourceContext context, string documentId, CancellationToken cancellationToken = default)
        => Task.FromResult<DocumentContent?>(null);
}

internal sealed class FileSystemFakeSource() : FakeDocumentSource("fileSystem");

internal sealed class AzureDevOpsFakeSource() : FakeDocumentSource("azureDevOps");

internal sealed class DuplicateFileSystemFakeSource() : FakeDocumentSource("FILESYSTEM");
