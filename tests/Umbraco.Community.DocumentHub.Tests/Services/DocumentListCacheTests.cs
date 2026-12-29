using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Services;

[TestFixture]
public class DocumentListCacheTests
{
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);

    private ManualTimeProvider _time = null!;
    private DocumentListCache _cache = null!;
    private int _loads;

    [SetUp]
    public void SetUp()
    {
        _time = new ManualTimeProvider();
        _cache = new DocumentListCache(_time);
        _loads = 0;
    }

    [Test]
    public async Task ReusesList_UntilItExpires()
    {
        DocumentCollectionOptions collection = Collection("guides");

        await Load(collection);
        _time.Advance(TimeSpan.FromMinutes(4));
        await Load(collection);
        Assert.That(_loads, Is.EqualTo(1));

        _time.Advance(TimeSpan.FromMinutes(1));
        await Load(collection);
        Assert.That(_loads, Is.EqualTo(2));
    }

    [Test]
    public async Task ZeroDuration_DisablesCaching()
    {
        DocumentCollectionOptions collection = Collection("guides");

        await Load(collection, TimeSpan.Zero);
        await Load(collection, TimeSpan.Zero);

        Assert.That(_loads, Is.EqualTo(2));
    }

    [Test]
    public async Task IsolatesCollections_AndSourceConfigurations()
    {
        await Load(Collection("guides"));
        await Load(Collection("releaseNotes"));
        await Load(Collection("guides", path: "/other"));
        await Load(Collection("guides", extension: ".pdf"));
        await Load(Collection("GUIDES"));

        // Only the last one is the same collection (aliases are case-insensitive) with the same configuration.
        Assert.That(_loads, Is.EqualTo(4));
    }

    [Test]
    public void Key_DoesNotContainSettingValues()
    {
        DocumentCollectionOptions collection = Collection("guides");
        collection.Settings["Token"] = "secret-token";

        Assert.That(DocumentListCache.GetKey(collection), Does.Not.Contain("secret-token").IgnoreCase);
    }

    [Test]
    public async Task DoesNotCacheFailures()
    {
        DocumentCollectionOptions collection = Collection("guides");

        Assert.ThrowsAsync<DocumentSourceException>(() => _cache.GetOrLoadAsync(
            collection, FiveMinutes, _ => throw new DocumentSourceException("down"), CancellationToken.None));
        await Load(collection);

        Assert.That(_loads, Is.EqualTo(1));
    }

    [Test]
    public async Task ConcurrentRequests_ShareOneLoad()
    {
        DocumentCollectionOptions collection = Collection("guides");
        var release = new TaskCompletionSource<IReadOnlyList<DocumentMetadata>>();
        int loads = 0;

        Task<IReadOnlyList<DocumentMetadata>> Start() => _cache.GetOrLoadAsync(
            collection, FiveMinutes, _ => { Interlocked.Increment(ref loads); return release.Task; }, CancellationToken.None);

        Task<IReadOnlyList<DocumentMetadata>>[] requests = [Start(), Start(), Start()];
        release.SetResult([RecordingDocumentSource.Document("a.md")]);
        await Task.WhenAll(requests);

        Assert.That(loads, Is.EqualTo(1));
    }

    [Test]
    public async Task ChangedDefaultSortField_LoadsAgain()
    {
        // Sources can leave out dates when a collection is not sorted on them.
        DocumentCollectionOptions collection = Collection("guides");
        await Load(collection);
        collection.SortBy = DocumentSortField.Modified;
        await Load(collection);

        Assert.That(_loads, Is.EqualTo(2));
    }

    [Test]
    public async Task CancelledRequest_DoesNotCancelTheSharedLoad()
    {
        DocumentCollectionOptions collection = Collection("guides");
        var release = new TaskCompletionSource<IReadOnlyList<DocumentMetadata>>();
        using var cancellation = new CancellationTokenSource();

        Task<IReadOnlyList<DocumentMetadata>> cancelled = _cache.GetOrLoadAsync(collection, FiveMinutes, _ => release.Task, cancellation.Token);
        Task<IReadOnlyList<DocumentMetadata>> other = _cache.GetOrLoadAsync(collection, FiveMinutes, _ => release.Task, CancellationToken.None);
        cancellation.Cancel();
        release.SetResult([RecordingDocumentSource.Document("a.md")]);

        Assert.CatchAsync<OperationCanceledException>(() => cancelled);
        Assert.That(await other, Has.Count.EqualTo(1));
    }

    private Task<IReadOnlyList<DocumentMetadata>> Load(DocumentCollectionOptions collection, TimeSpan? duration = null)
        => _cache.GetOrLoadAsync(
            collection,
            duration ?? FiveMinutes,
            _ =>
            {
                _loads++;
                return Task.FromResult<IReadOnlyList<DocumentMetadata>>([RecordingDocumentSource.Document("a.md")]);
            },
            CancellationToken.None);

    private static DocumentCollectionOptions Collection(string alias, string path = "/docs", string extension = ".md") => new()
    {
        Alias = alias,
        Name = alias,
        Source = "memory",
        Settings = new(StringComparer.OrdinalIgnoreCase) { ["Path"] = path },
        FileExtensions = [extension],
    };
}
