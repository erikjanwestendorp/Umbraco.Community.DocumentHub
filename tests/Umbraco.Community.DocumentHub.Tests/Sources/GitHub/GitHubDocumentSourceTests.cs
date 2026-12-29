using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Logging;
using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Sources.GitHub;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Sources.GitHub;

[TestFixture]
public class GitHubDocumentSourceTests
{
    private const string Token = "secret-pat";

    private const string TreeJson = """
        {
          "sha": "c1",
          "truncated": false,
          "tree": [
            { "path": "README.md", "mode": "100644", "type": "blob", "sha": "b0", "size": 1 },
            { "path": "docs", "mode": "040000", "type": "tree", "sha": "t0" },
            { "path": "docs/release-notes", "mode": "040000", "type": "tree", "sha": "t1" },
            { "path": "docs/release-notes/1.0.md", "mode": "100644", "type": "blob", "sha": "b1", "size": 5 },
            { "path": "docs/release-notes/2.0 beta.md", "mode": "100644", "type": "blob", "sha": "b2", "size": 20 },
            { "path": "docs/release-notes/logo.svg", "mode": "100644", "type": "blob", "sha": "b3", "size": 30 },
            { "path": "docs/release-notes/.hidden.md", "mode": "100644", "type": "blob", "sha": "b4", "size": 40 },
            { "path": "docs/release-notes/link.md", "mode": "120000", "type": "blob", "sha": "b5", "size": 6 },
            { "path": "docs/release-notes/module.md", "mode": "160000", "type": "commit", "sha": "s1" },
            { "path": "docs/release-notes/archive", "mode": "040000", "type": "tree", "sha": "t2" },
            { "path": "docs/release-notes/archive/0.9.md", "mode": "100644", "type": "blob", "sha": "b6", "size": 60 },
            { "path": "docs/release-notes-old/0.1.md", "mode": "100644", "type": "blob", "sha": "b7", "size": 70 }
          ]
        }
        """;

    private ManualTimeProvider _time = null!;
    private RecordingLogger _logger = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new ManualTimeProvider();
        _logger = new RecordingLogger();
    }

    [Test]
    public async Task PublicRepository_IsListedWithoutToken_FromTheDefaultBranch()
    {
        var handler = new FakeHttpMessageHandler(_ => Tree());

        IReadOnlyList<DocumentMetadata> documents = await Source(handler).GetDocumentsAsync(
            Context(new() { ["PersonalAccessToken"] = null, ["Branch"] = "" }));

        HttpRequestMessage request = handler.Requests.Single();
        Assert.Multiple(() =>
        {
            Assert.That(documents.Select(document => document.Id), Is.EqualTo(new[] { "1.0.md", "2.0 beta.md" }));
            DocumentMetadata second = documents[1];
            Assert.That(second.FileName, Is.EqualTo("2.0 beta.md"));
            Assert.That(second.DisplayName, Is.EqualTo("2.0 beta"));
            Assert.That(second.MimeType, Is.EqualTo("text/markdown"));
            Assert.That(second.Size, Is.EqualTo(20));
            Assert.That(second.Modified, Is.Null);
            Assert.That(second.Version, Is.EqualTo("b2"));
            Assert.That(second.SourceUrl!.AbsoluteUri, Is.EqualTo(
                "https://github.com/my-org/docs-repo/blob/HEAD/docs/release-notes/2.0%20beta.md"));

            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo("https://api.github.com/repos/my-org/docs-repo/git/trees/HEAD?recursive=1"));
            Assert.That(request.Headers.Authorization, Is.Null);
            Assert.That(request.Headers.UserAgent.ToString(), Is.EqualTo("Umbraco.Community.DocumentHub"));
            Assert.That(request.Headers.Accept.ToString(), Is.EqualTo("application/vnd.github+json"));
        });
    }

    [Test]
    public async Task PrivateRepository_SendsTheTokenAsBearer_AndEscapesTheBranch()
    {
        var handler = new FakeHttpMessageHandler(_ => Tree());

        IReadOnlyList<DocumentMetadata> documents = await Source(handler).GetDocumentsAsync(Context(new() { ["Branch"] = "feature/docs" }));

        HttpRequestMessage request = handler.Requests.Single();
        Assert.Multiple(() =>
        {
            Assert.That(request.Headers.Authorization, Is.EqualTo(new AuthenticationHeaderValue("Bearer", Token)));
            Assert.That(request.RequestUri!.AbsoluteUri, Does.Contain("/git/trees/feature%2Fdocs?"));
            Assert.That(documents[0].SourceUrl!.AbsoluteUri, Is.EqualTo("https://github.com/my-org/docs-repo/blob/feature/docs/docs/release-notes/1.0.md"));
        });
    }

    [Test]
    public async Task Subdirectories_AreIncluded_WhenEnabled()
    {
        IReadOnlyList<DocumentMetadata> documents = await Source(new FakeHttpMessageHandler(_ => Tree()))
            .GetDocumentsAsync(Context(new() { ["IncludeSubdirectories"] = "true" }));

        Assert.That(documents.Select(document => document.Id), Is.EqualTo(new[] { "1.0.md", "2.0 beta.md", "archive/0.9.md" }));
    }

    [Test]
    public async Task WithoutPath_TheRepositoryRootIsListed()
    {
        IReadOnlyList<DocumentMetadata> documents = await Source(new FakeHttpMessageHandler(_ => Tree()))
            .GetDocumentsAsync(Context(new() { ["Path"] = null }));

        Assert.That(documents.Select(document => document.Id), Is.EqualTo(new[] { "README.md" }));
    }

    [Test]
    public void MissingDirectory_IsReported()
    {
        var exception = Assert.ThrowsAsync<DocumentSourceException>(() => Source(new FakeHttpMessageHandler(_ => Tree()))
            .GetDocumentsAsync(Context(new() { ["Path"] = "/Docs" })));

        Assert.That(exception!.Message, Does.Contain("directory '/Docs'").And.Contain("case-sensitive"));
    }

    [TestCase("https://github.example.com/api/v3/", "https://github.example.com/api/v3/repos/", "https://github.example.com/my-org/")]
    [TestCase("https://api.example.ghe.com", "https://api.example.ghe.com/repos/", "https://example.ghe.com/my-org/")]
    public async Task BaseUrl_IsUsedForRequests_AndForTheWebLink(string baseUrl, string apiPrefix, string webPrefix)
    {
        var handler = new FakeHttpMessageHandler(_ => Tree());

        IReadOnlyList<DocumentMetadata> documents = await Source(handler).GetDocumentsAsync(Context(new() { ["BaseUrl"] = baseUrl }));

        Assert.Multiple(() =>
        {
            Assert.That(handler.Requests.Single().RequestUri!.AbsoluteUri, Does.StartWith(apiPrefix));
            Assert.That(documents[0].SourceUrl!.AbsoluteUri, Does.StartWith(webPrefix));
        });
    }

    [Test]
    public async Task TruncatedTree_IsLogged_AndTheAvailableDocumentsAreListed()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TreeJson.Replace("\"truncated\": false", "\"truncated\": true")));

        IReadOnlyList<DocumentMetadata> documents = await Source(handler).GetDocumentsAsync(Context());

        Assert.Multiple(() =>
        {
            Assert.That(documents, Has.Count.EqualTo(2));
            Assert.That(_logger.Warnings.Single(), Does.Contain("incomplete").And.Contain("'releaseNotes'"));
        });
    }

    [TestCase(HttpStatusCode.Unauthorized, "refused access")]
    [TestCase(HttpStatusCode.Forbidden, "refused access")]
    [TestCase(HttpStatusCode.NotFound, "no access")]
    [TestCase(HttpStatusCode.MovedPermanently, "renamed or moved")]
    [TestCase(HttpStatusCode.InternalServerError, "HTTP 500")]
    public void Failures_AreReported_WithoutTheToken(HttpStatusCode status, string expected)
    {
        var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(status));

        var exception = Assert.ThrowsAsync<DocumentSourceException>(() => Source(handler).GetDocumentsAsync(Context()));

        Assert.That(exception!.Message, Does.Contain(expected)
            .And.Contain("'releaseNotes'").And.Contain($"HTTP {(int)status}").And.Not.Contain(Token));
    }

    [Test]
    public void UnexpectedResponse_IsReported()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json("<html>not json</html>"));

        var exception = Assert.ThrowsAsync<DocumentSourceException>(() => Source(handler).GetDocumentsAsync(Context()));

        Assert.That(exception!.Message, Does.Contain("unexpected response"));
    }

    [TestCase("Owner", " ")]
    [TestCase("Repository", null)]
    [TestCase("BaseUrl", "http://api.github.com")]
    [TestCase("BaseUrl", "not a url")]
    [TestCase("Path", "/docs/../secrets")]
    [TestCase("PersonalAccessToken", "secret\npat")]
    public void InvalidSettings_AreReported_BeforeAnyRequest(string setting, string? value)
    {
        var handler = new FakeHttpMessageHandler(_ => Tree());

        var exception = Assert.ThrowsAsync<DocumentSourceException>(() => Source(handler).GetDocumentsAsync(Context(new() { [setting] = value })));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Does.Contain("Settings:" + setting).And.Contain("'releaseNotes'").And.Not.Contain("secret\n"));
            Assert.That(handler.Requests, Is.Empty);
        });
    }

    [TestCase(HttpStatusCode.Forbidden)]
    [TestCase(HttpStatusCode.TooManyRequests)]
    public void RateLimit_WithoutEarlierList_IsReportedWithTheResetTime(HttpStatusCode status)
    {
        var handler = new FakeHttpMessageHandler(_ => RateLimited(status));

        var exception = Assert.ThrowsAsync<DocumentSourceException>(() => Source(handler).GetDocumentsAsync(Context(new() { ["PersonalAccessToken"] = null })));

        Assert.That(exception!.Message, Does.Contain("rate limit").And.Contain("2026-12-01 13:00:00 UTC").And.Contain("Configure a token"));
    }

    [Test]
    public async Task RateLimit_KeepsTheLastList_AndLogsTheResetTime()
    {
        bool limited = false;
        GitHubDocumentSource source = Source(new FakeHttpMessageHandler(_ => limited ? RateLimited() : Tree()));
        IReadOnlyList<DocumentMetadata> before = await source.GetDocumentsAsync(Context());
        limited = true;

        IReadOnlyList<DocumentMetadata> after = await source.GetDocumentsAsync(Context());

        Assert.Multiple(() =>
        {
            Assert.That(after, Is.EqualTo(before));
            Assert.That(_logger.Warnings.Single(), Does.Contain("rate limit").And.Contain("2026-12-01 13:00:00 UTC"));
        });
    }

    [Test]
    public async Task SecondaryRateLimit_UsesRetryAfter()
    {
        bool limited = false;
        GitHubDocumentSource source = Source(new FakeHttpMessageHandler(_ =>
        {
            if (!limited)
            {
                return Tree();
            }

            var response = new HttpResponseMessage(HttpStatusCode.Forbidden);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromMinutes(1));
            return response;
        }));
        await source.GetDocumentsAsync(Context());
        limited = true;

        await source.GetDocumentsAsync(Context());

        Assert.That(_logger.Warnings.Single(), Does.Contain("2026-12-01 12:01:00 UTC"));
    }

    [Test]
    public async Task List_IsRevalidatedWithItsETag()
    {
        var handler = new FakeHttpMessageHandler(request => request.Headers.IfNoneMatch.Count > 0
            ? new HttpResponseMessage(HttpStatusCode.NotModified)
            : Tree(etag: "\"v1\""));
        GitHubDocumentSource source = Source(handler);

        IReadOnlyList<DocumentMetadata> first = await source.GetDocumentsAsync(Context());
        IReadOnlyList<DocumentMetadata> second = await source.GetDocumentsAsync(Context());

        Assert.Multiple(() =>
        {
            Assert.That(second, Is.EqualTo(first).And.Not.Empty);
            Assert.That(handler.Requests[0].Headers.IfNoneMatch, Is.Empty);
            Assert.That(handler.Requests[1].Headers.IfNoneMatch.ToString(), Is.EqualTo("W/\"v1\""));
        });
    }

    [Test]
    public async Task LastList_IsNotUsed_WhenTheTokenChanged()
    {
        bool refused = false;
        var handler = new FakeHttpMessageHandler(_ => refused ? RateLimited() : Tree(etag: "\"v1\""));
        GitHubDocumentSource source = Source(handler);
        await source.GetDocumentsAsync(Context());
        refused = true;

        Assert.ThrowsAsync<DocumentSourceException>(() => source.GetDocumentsAsync(Context(new() { ["PersonalAccessToken"] = "other" })));
        Assert.That(handler.Requests[1].Headers.IfNoneMatch, Is.Empty);
    }

    [Test]
    public async Task Dates_AreRead_WhenSortedOnModified_AndOnlyAgainForChangedFiles()
    {
        string tree = TreeJson;
        var handler = new FakeHttpMessageHandler(request => IsCommits(request) ? Commits("2026-01-02T10:00:00Z") : FakeHttpMessageHandler.Json(tree));
        GitHubDocumentSource source = Source(handler);
        DocumentSourceContext context = Context(sortBy: DocumentSortField.Modified);

        IReadOnlyList<DocumentMetadata> documents = await source.GetDocumentsAsync(context);

        Assert.Multiple(() =>
        {
            Assert.That(documents.Select(document => document.Modified), Is.All.EqualTo(new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.Zero)));
            Assert.That(handler.Requests.Where(IsCommits).Select(request => request.RequestUri!.Query), Is.EquivalentTo(new[]
            {
                "?path=docs%2Frelease-notes%2F1.0.md&per_page=1&sha=main",
                "?path=docs%2Frelease-notes%2F2.0%20beta.md&per_page=1&sha=main",
            }));
        });

        handler.Requests.Clear();
        tree = TreeJson.Replace("\"b1\"", "\"b1-changed\"");
        documents = await source.GetDocumentsAsync(context);

        Assert.Multiple(() =>
        {
            Assert.That(documents.Select(document => document.Modified), Has.None.Null);
            Assert.That(handler.Requests.Single(IsCommits).RequestUri!.Query, Does.Contain("1.0.md"));
        });
    }

    [Test]
    public async Task Dates_StayEmpty_WhenTheRateLimitIsReached_AndAreReadLater()
    {
        bool limited = true;
        GitHubDocumentSource source = Source(new FakeHttpMessageHandler(request => !IsCommits(request) ? Tree()
            : limited ? RateLimited() : Commits("2026-01-02T10:00:00Z")));
        DocumentSourceContext context = Context(sortBy: DocumentSortField.Modified);

        IReadOnlyList<DocumentMetadata> first = await source.GetDocumentsAsync(context);
        limited = false;
        IReadOnlyList<DocumentMetadata> second = await source.GetDocumentsAsync(context);

        Assert.Multiple(() =>
        {
            Assert.That(first, Has.Count.EqualTo(2));
            Assert.That(first.Select(document => document.Modified), Is.All.Null);
            Assert.That(_logger.Warnings.Single(), Does.Contain("modified date").And.Contain("2026-12-01 13:00:00 UTC"));
            Assert.That(second.Select(document => document.Modified), Has.None.Null);
        });
    }

    [Test]
    public async Task Content_IsReadByTheBlobOfTheList()
    {
        var handler = new FakeHttpMessageHandler(request => IsBlob(request) ? FakeHttpMessageHandler.Bytes("# 1.0"u8.ToArray()) : Tree());
        GitHubDocumentSource source = Source(handler);
        await source.GetDocumentsAsync(Context());

        await using DocumentContent? content = await source.GetContentAsync(Context(), "1.0.md");

        using var reader = new StreamReader(content!.Content, Encoding.UTF8);
        string text = await reader.ReadToEndAsync();
        HttpRequestMessage request = handler.Requests[^1];
        Assert.Multiple(() =>
        {
            Assert.That(text, Is.EqualTo("# 1.0"));
            Assert.That(content.Metadata.Id, Is.EqualTo("1.0.md"));
            Assert.That(content.Metadata.Size, Is.EqualTo(5));
            Assert.That(content.Metadata.Version, Is.EqualTo("b1"));
            Assert.That(handler.Requests, Has.Count.EqualTo(2), "one for the list, one for the content");
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo("https://api.github.com/repos/my-org/docs-repo/git/blobs/b1"));
            Assert.That(request.Headers.Accept.ToString(), Is.EqualTo("application/vnd.github.raw+json"));
            Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo(Token));
        });
    }

    [Test]
    public async Task Content_RevalidatesAnOldList()
    {
        string tree = TreeJson;
        var handler = new FakeHttpMessageHandler(request => IsBlob(request) ? FakeHttpMessageHandler.Bytes([1]) : FakeHttpMessageHandler.Json(tree));
        GitHubDocumentSource source = Source(handler);
        await source.GetDocumentsAsync(Context());
        tree = TreeJson.Replace("\"b1\"", "\"b1-changed\"");
        _time.Advance(GitHubDocumentSource.ListingLifetime);

        await using DocumentContent? content = await source.GetContentAsync(Context(), "1.0.md");

        Assert.That(content!.Metadata.Version, Is.EqualTo("b1-changed"));
    }

    [TestCase("../secret.md")]
    [TestCase("/docs/release-notes/1.0.md")]
    [TestCase("a\\b.md")]
    [TestCase(".hidden.md")]
    [TestCase("archive/0.9.md")]
    [TestCase("logo.svg")]
    [TestCase("")]
    public async Task Content_RejectsUnsafeOrDisallowedIds_WithoutRequests(string documentId)
    {
        var handler = new FakeHttpMessageHandler(_ => throw new AssertionException("No request expected."));

        Assert.That(await Source(handler).GetContentAsync(Context(), documentId), Is.Null);
    }

    [TestCase("missing.md")]
    [TestCase("link.md")]
    public async Task Content_ReturnsNull_ForDocumentsThatAreNotInTheList(string documentId)
    {
        var handler = new FakeHttpMessageHandler(_ => Tree());

        Assert.That(await Source(handler).GetContentAsync(Context(), documentId), Is.Null);
        Assert.That(handler.Requests.Where(IsBlob), Is.Empty);
    }

    private GitHubDocumentSource Source(HttpMessageHandler handler) => new(new FakeHttpClientFactory(handler), _time, _logger);

    private static bool IsCommits(HttpRequestMessage request) => request.RequestUri!.AbsolutePath.EndsWith("/commits");

    private static bool IsBlob(HttpRequestMessage request) => request.RequestUri!.AbsolutePath.Contains("/git/blobs/");

    private static HttpResponseMessage Tree(string? etag = null)
    {
        HttpResponseMessage response = FakeHttpMessageHandler.Json(TreeJson);
        response.Headers.ETag = etag is null ? null : new EntityTagHeaderValue(etag, isWeak: true);
        return response;
    }

    private static HttpResponseMessage Commits(string date)
        => FakeHttpMessageHandler.Json($$"""[ { "sha": "c1", "commit": { "committer": { "date": "{{date}}" } } } ]""");

    /// <summary>The primary rate limit, which resets an hour after the start of the test.</summary>
    private HttpResponseMessage RateLimited(HttpStatusCode status = HttpStatusCode.Forbidden)
    {
        var response = new HttpResponseMessage(status);
        response.Headers.Add("X-RateLimit-Remaining", "0");
        response.Headers.Add("X-RateLimit-Reset", _time.Now.AddHours(1).ToUnixTimeSeconds().ToString());
        return response;
    }

    private static DocumentSourceContext Context(Dictionary<string, string?>? overrides = null, DocumentSortField sortBy = DocumentSortField.Name)
    {
        var settings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["Owner"] = "my-org",
            ["Repository"] = "docs-repo",
            ["Branch"] = "main",
            ["Path"] = "/docs/release-notes/",
            ["PersonalAccessToken"] = Token,
        };

        foreach ((string key, string? value) in overrides ?? [])
        {
            settings[key] = value;
        }

        return new DocumentSourceContext("releaseNotes", settings, [".md"]) { SortBy = sortBy };
    }

    private sealed class RecordingLogger : ILogger<GitHubDocumentSource>
    {
        public List<string> Warnings { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                Warnings.Add(formatter(state, exception));
            }
        }
    }
}
