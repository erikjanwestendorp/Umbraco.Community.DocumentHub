using Microsoft.Extensions.Options;
using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Services;

[TestFixture]
public class DocumentHubServiceTests
{
    [Test]
    public async Task GetDocumentsAsync_ReturnsNull_ForUnknownCollection()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create();

        Assert.That(await service.GetDocumentsAsync("unknown"), Is.Null);
        Assert.That(source.Contexts, Is.Empty);
    }

    [Test]
    public async Task GetDocumentsAsync_PassesCollectionSettingsToSource_AndResolvesAliasCaseInsensitive()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create();
        source.DocumentsByCollection["releaseNotes"] = [RecordingDocumentSource.Document("1.0.md")];

        IReadOnlyList<DocumentMetadata>? documents = await service.GetDocumentsAsync("RELEASENOTES");

        Assert.Multiple(() =>
        {
            Assert.That(documents, Has.Count.EqualTo(1));
            Assert.That(source.Contexts.Single().CollectionAlias, Is.EqualTo("releaseNotes"));
            Assert.That(source.Contexts.Single().Settings["Path"], Is.EqualTo("/release-notes"));
            Assert.That(source.Contexts.Single().FileExtensions, Is.EquivalentTo(new[] { ".md" }));
        });
    }

    [Test]
    public async Task GetDocumentsAsync_AppliesCollectionDefaultSort()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create();
        source.DocumentsByCollection["releaseNotes"] =
        [
            RecordingDocumentSource.Document("1.0.md", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
            RecordingDocumentSource.Document("unknown-date.md"),
            RecordingDocumentSource.Document("1.1.md", new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero)),
        ];

        IReadOnlyList<DocumentMetadata>? documents = await service.GetDocumentsAsync("releaseNotes");

        Assert.That(documents!.Select(document => document.Id), Is.EqualTo(new[] { "1.1.md", "1.0.md", "unknown-date.md" }));
    }

    [Test]
    public async Task GetDocumentsAsync_AppliesQueryFilterAndSortField_KeepingTheDefaultDirection()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create();
        source.DocumentsByCollection["releaseNotes"] =
        [
            RecordingDocumentSource.Document("1.0.md", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
            RecordingDocumentSource.Document("1.1.md", new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero)),
            RecordingDocumentSource.Document("2.0.md"),
        ];

        IReadOnlyList<DocumentMetadata>? documents = await service.GetDocumentsAsync(
            "releaseNotes",
            new DocumentListQuery { Filter = "1.", SortBy = DocumentSortField.Name });

        // releaseNotes sorts descending by default; only the field is overridden.
        Assert.That(documents!.Select(document => document.Id), Is.EqualTo(new[] { "1.1.md", "1.0.md" }));
    }

    [Test]
    public async Task GetContentAsync_ResolvesDocumentOnlyWithinRequestedCollection()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create();
        source.DocumentsByCollection["releaseNotes"] = [RecordingDocumentSource.Document("secret.md")];
        source.DocumentsByCollection["userGuides"] = [RecordingDocumentSource.Document("guide.md")];

        await using DocumentContent? fromOwnCollection = await service.GetContentAsync("releaseNotes", "secret.md");
        DocumentContent? fromOtherCollection = await service.GetContentAsync("userGuides", "secret.md");

        Assert.Multiple(() =>
        {
            Assert.That(fromOwnCollection, Is.Not.Null);
            Assert.That(fromOtherCollection, Is.Null);
            Assert.That(source.Contexts.Last().CollectionAlias, Is.EqualTo("userGuides"));
        });
    }

    [TestCase("")]
    [TestCase("  ")]
    public async Task GetContentAsync_ReturnsNull_ForEmptyId_WithoutCallingSource(string id)
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create();

        Assert.That(await service.GetContentAsync("releaseNotes", id), Is.Null);
        Assert.That(source.Contexts, Is.Empty);
    }

    [Test]
    public async Task GetContentAsync_ReturnsNull_ForUnknownCollection()
    {
        (var service, _) = DocumentHubTestServices.Create();

        Assert.That(await service.GetContentAsync("unknown", "guide.md"), Is.Null);
    }

    [Test]
    public async Task GetDocumentsAsync_CachesTheSourceList_PerCollection_ButFiltersAndSortsEveryRequest()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create();
        source.DocumentsByCollection["userGuides"] = [RecordingDocumentSource.Document("a.md"), RecordingDocumentSource.Document("b.md")];

        await service.GetDocumentsAsync("userGuides");
        IReadOnlyList<DocumentMetadata>? filtered = await service.GetDocumentsAsync("userGuides", new DocumentListQuery { Filter = "b" });
        await service.GetDocumentsAsync("releaseNotes");

        Assert.Multiple(() =>
        {
            Assert.That(filtered!.Select(document => document.Id), Is.EqualTo(new[] { "b.md" }));
            Assert.That(source.Contexts.Select(context => context.CollectionAlias), Is.EqualTo(new[] { "userGuides", "releaseNotes" }));
        });
    }

    [Test]
    public async Task GetDocumentsAsync_CallsSourceEveryTime_WhenCachingIsDisabled()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create(new() { ["Umbraco:DocumentHub:CacheDuration"] = "00:00:00" });

        await service.GetDocumentsAsync("userGuides");
        await service.GetDocumentsAsync("userGuides");

        Assert.That(source.Contexts, Has.Count.EqualTo(2));
    }

    [Test]
    public void UnexpectedSourceErrors_BecomeDocumentSourceExceptions_AndAreNotCached()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create();
        source.ThrowOnAccess = new HttpRequestException("Connection refused");

        var listError = Assert.ThrowsAsync<DocumentSourceException>(() => service.GetDocumentsAsync("userGuides"));
        var contentError = Assert.ThrowsAsync<DocumentSourceException>(() => service.GetContentAsync("userGuides", "a.md"));
        source.ThrowOnAccess = null;

        Assert.Multiple(async () =>
        {
            Assert.That(listError!.InnerException, Is.TypeOf<HttpRequestException>());
            Assert.That(listError.Message, Is.EqualTo("Source 'memory' failed for collection 'userGuides'."));
            Assert.That(contentError!.InnerException, Is.TypeOf<HttpRequestException>());
            Assert.That(await service.GetDocumentsAsync("userGuides"), Is.Empty);
        });
    }

    [Test]
    public void Cancellation_IsPassedOn()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create(new() { ["Umbraco:DocumentHub:CacheDuration"] = "00:00:00" });
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        source.ThrowOnAccess = new OperationCanceledException(cancellation.Token);

        Assert.CatchAsync<OperationCanceledException>(() => service.GetDocumentsAsync("userGuides", cancellationToken: cancellation.Token));
    }

    [Test]
    public void GetContentAsync_Throws_WhenReportedSizeExceedsLimit()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create(new() { ["Umbraco:DocumentHub:MaxFileSize"] = "100" });
        source.DocumentsByCollection["userGuides"] = [RecordingDocumentSource.Document("big.pdf") with { Size = 101 }];

        var exception = Assert.ThrowsAsync<DocumentTooLargeException>(() => service.GetContentAsync("userGuides", "big.pdf"));

        Assert.That(exception!.MaxFileSize, Is.EqualTo(100));
    }

    [Test]
    public void GetContentAsync_Throws_WhenSeekableStreamExceedsLimit_EvenWithoutReportedSize()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create(new() { ["Umbraco:DocumentHub:MaxFileSize"] = "10" });
        source.DocumentsByCollection["userGuides"] = [RecordingDocumentSource.Document("guide.md")];

        Assert.ThrowsAsync<DocumentTooLargeException>(() => service.GetContentAsync("userGuides", "guide.md"));
    }

    [Test]
    public async Task GetContentAsync_CutsOffNonSeekableStreams_AtTheLimit()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create(new() { ["Umbraco:DocumentHub:MaxFileSize"] = "10" });
        source.DocumentsByCollection["userGuides"] = [RecordingDocumentSource.Document("guide.md")];
        source.StreamFactory = _ => new NonSeekableStream(new byte[11]);

        await using DocumentContent? content = await service.GetContentAsync("userGuides", "guide.md");

        Assert.ThrowsAsync<DocumentTooLargeException>(() => content!.Content.CopyToAsync(Stream.Null));
    }

    [Test]
    public async Task GetContentAsync_UsesCollectionMaxFileSize_OverTheGlobalOne()
    {
        (var service, RecordingDocumentSource source) = DocumentHubTestServices.Create(new()
        {
            ["Umbraco:DocumentHub:MaxFileSize"] = "10",
            ["Umbraco:DocumentHub:Collections:1:MaxFileSize"] = "1000",
        });
        source.DocumentsByCollection["userGuides"] = [RecordingDocumentSource.Document("guide.md") with { Size = 500 }];
        source.StreamFactory = _ => new NonSeekableStream(new byte[500]);

        await using DocumentContent? content = await service.GetContentAsync("userGuides", "guide.md");

        Assert.DoesNotThrowAsync(() => content!.Content.CopyToAsync(Stream.Null));
    }

    [Test]
    public void InvalidConfiguration_ThrowsOptionsValidationException()
    {
        (var service, _) = DocumentHubTestServices.Create(new() { ["Umbraco:DocumentHub:Collections:1:Alias"] = "releaseNotes" });

        Assert.Throws<OptionsValidationException>(() => service.GetConfiguration());
        Assert.ThrowsAsync<OptionsValidationException>(() => service.GetDocumentsAsync("releaseNotes"));
    }
}
