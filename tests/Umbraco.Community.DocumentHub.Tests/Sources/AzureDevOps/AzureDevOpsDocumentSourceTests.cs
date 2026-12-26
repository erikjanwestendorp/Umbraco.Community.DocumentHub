using System.Net;
using System.Text;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Sources.AzureDevOps;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Sources.AzureDevOps;

[TestFixture]
public class AzureDevOpsDocumentSourceTests
{
    private const string Token = "secret-pat";

    private const string ListJson = """
        {
          "count": 7,
          "value": [
            { "objectId": "t1", "gitObjectType": "tree", "path": "/docs/release-notes", "isFolder": true },
            { "objectId": "b1", "gitObjectType": "blob", "path": "/docs/release-notes/1.0.md",
              "latestProcessedChange": { "author": { "date": "2026-01-01T10:00:00Z" }, "committer": { "date": "2026-01-02T10:00:00Z" } } },
            { "objectId": "b2", "gitObjectType": "blob", "path": "/docs/release-notes/2.0.md" },
            { "objectId": "b3", "gitObjectType": "blob", "path": "/docs/release-notes/logo.svg" },
            { "objectId": "b4", "gitObjectType": "blob", "path": "/docs/release-notes/.hidden.md" },
            { "objectId": "t2", "gitObjectType": "tree", "path": "/docs/release-notes/archive", "isFolder": true },
            { "objectId": "b5", "gitObjectType": "blob", "path": "/docs/release-notes/archive/0.9.md" },
            { "objectId": "b6", "gitObjectType": "blob", "path": "/docs/other/3.0.md" }
          ]
        }
        """;

    [Test]
    public async Task GetDocumentsAsync_ListsFilesOfTheDirectory_WithCommitDateVersionAndWebLink()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(ListJson));

        IReadOnlyList<DocumentMetadata> documents = await Source(handler).GetDocumentsAsync(Context());

        HttpRequestMessage request = handler.Requests.Single();
        Assert.Multiple(() =>
        {
            Assert.That(documents.Select(document => document.Id), Is.EqualTo(new[] { "1.0.md", "2.0.md" }));
            DocumentMetadata first = documents[0];
            Assert.That(first.FileName, Is.EqualTo("1.0.md"));
            Assert.That(first.DisplayName, Is.EqualTo("1.0"));
            Assert.That(first.MimeType, Is.EqualTo("text/markdown"));
            Assert.That(first.Size, Is.Null);
            Assert.That(first.Modified, Is.EqualTo(new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.Zero)));
            Assert.That(first.Version, Is.EqualTo("b1"));
            Assert.That(first.SourceUrl!.AbsoluteUri, Is.EqualTo(
                "https://dev.azure.com/my-org/My%20Project/_git/docs-repo?path=%2Fdocs%2Frelease-notes%2F1.0.md&version=GBmain"));
            Assert.That(documents[1].Modified, Is.Null);

            Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(request.RequestUri!.GetLeftPart(UriPartial.Path), Is.EqualTo(
                "https://dev.azure.com/my-org/My%20Project/_apis/git/repositories/docs-repo/items"));
            Assert.That(request.RequestUri.Query, Does.Contain("scopePath=%2Fdocs%2Frelease-notes")
                .And.Contain("recursionLevel=OneLevel")
                .And.Contain("latestProcessedChange=true")
                .And.Contain("versionDescriptor.version=main&versionDescriptor.versionType=branch")
                .And.Contain("api-version=7.1"));
            Assert.That(request.Headers.Authorization!.Scheme, Is.EqualTo("Basic"));
            Assert.That(
                Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers.Authorization.Parameter!)),
                Is.EqualTo(":" + Token));
        });
    }

    [Test]
    public async Task GetDocumentsAsync_IncludesSubdirectories_WhenEnabled()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(ListJson));

        IReadOnlyList<DocumentMetadata> documents = await Source(handler).GetDocumentsAsync(Context(new() { ["IncludeSubdirectories"] = "true" }));

        Assert.Multiple(() =>
        {
            Assert.That(documents.Select(document => document.Id), Is.EqualTo(new[] { "1.0.md", "2.0.md", "archive/0.9.md" }));
            Assert.That(handler.Requests.Single().RequestUri!.Query, Does.Contain("recursionLevel=Full"));
        });
    }

    [Test]
    public async Task GetDocumentsAsync_WithoutTokenOrBranch_SendsNoCredentials_AndUsesDefaultBranch()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json("""{ "value": [] }"""));

        await Source(handler).GetDocumentsAsync(Context(new() { ["PersonalAccessToken"] = null, ["Branch"] = "", ["Path"] = null }));

        HttpRequestMessage request = handler.Requests.Single();
        Assert.Multiple(() =>
        {
            Assert.That(request.Headers.Authorization, Is.Null);
            Assert.That(request.RequestUri!.Query, Does.Not.Contain("versionDescriptor"));
            Assert.That(request.RequestUri.Query, Does.Contain("scopePath=%2F&"));
        });
    }

    [Test]
    public async Task GetDocumentsAsync_UsesBaseUrl_ForAzureDevOpsServer()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json("""{ "value": [] }"""));

        await Source(handler).GetDocumentsAsync(Context(new() { ["BaseUrl"] = "https://devops.example.com/tfs/" }));

        Assert.That(handler.Requests.Single().RequestUri!.AbsoluteUri, Does.StartWith("https://devops.example.com/tfs/my-org/My%20Project/_apis/git/"));
    }

    [TestCase(HttpStatusCode.Unauthorized)]
    [TestCase(HttpStatusCode.Forbidden)]
    [TestCase(HttpStatusCode.NonAuthoritativeInformation)]
    [TestCase(HttpStatusCode.Redirect)]
    public void GetDocumentsAsync_ReportsRefusedAccess_WithoutTheToken(HttpStatusCode status)
    {
        var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(status) { Content = new StringContent("<html>Sign in</html>") });

        var exception = Assert.ThrowsAsync<DocumentSourceException>(() => Source(handler).GetDocumentsAsync(Context()));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Does.Contain("refused access").And.Contain("Code (Read)").And.Contain($"HTTP {(int)status}"));
            Assert.That(exception.Message, Does.Not.Contain(Token));
        });
    }

    [TestCase(HttpStatusCode.NotFound, "could not find")]
    [TestCase(HttpStatusCode.InternalServerError, "HTTP 500")]
    public void GetDocumentsAsync_ReportsUpstreamFailures(HttpStatusCode status, string expected)
    {
        var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(status));

        var exception = Assert.ThrowsAsync<DocumentSourceException>(() => Source(handler).GetDocumentsAsync(Context()));

        Assert.That(exception!.Message, Does.Contain(expected).And.Contain("'releaseNotes'"));
    }

    [Test]
    public void GetDocumentsAsync_ReportsUnexpectedResponses()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json("<html>not json</html>"));

        var exception = Assert.ThrowsAsync<DocumentSourceException>(() => Source(handler).GetDocumentsAsync(Context()));

        Assert.That(exception!.Message, Does.Contain("unexpected response"));
    }

    [Test]
    public void GetDocumentsAsync_HonoursCancellation()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(ListJson));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.CatchAsync<OperationCanceledException>(() => Source(handler).GetDocumentsAsync(Context(), cancellation.Token));
    }

    [TestCase("Organization")]
    [TestCase("Project")]
    [TestCase("Repository")]
    public void MissingRequiredSetting_IsReported(string setting)
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(ListJson));

        var exception = Assert.ThrowsAsync<DocumentSourceException>(() => Source(handler).GetDocumentsAsync(Context(new() { [setting] = " " })));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Does.Contain("Settings:" + setting));
            Assert.That(handler.Requests, Is.Empty);
        });
    }

    [TestCase("BaseUrl", "http://dev.azure.com")]
    [TestCase("BaseUrl", "not a url")]
    [TestCase("Path", "/docs/../secrets")]
    public void UnsafeSettings_AreRejected_BeforeAnyRequest(string setting, string value)
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(ListJson));

        Assert.ThrowsAsync<DocumentSourceException>(() => Source(handler).GetDocumentsAsync(Context(new() { [setting] = value })));
        Assert.That(handler.Requests, Is.Empty);
    }

    [Test]
    public async Task GetContentAsync_ResolvesTheItem_AndStreamsItsBlob()
    {
        byte[] bytes = Encoding.UTF8.GetBytes("# 1.0");
        var handler = new FakeHttpMessageHandler(request => request.RequestUri!.AbsolutePath.Contains("/blobs/")
            ? FakeHttpMessageHandler.Bytes(bytes)
            : FakeHttpMessageHandler.Json("""
                { "objectId": "b1", "gitObjectType": "blob", "path": "/docs/release-notes/1.0.md",
                  "latestProcessedChange": { "committer": { "date": "2026-01-02T10:00:00Z" } } }
                """));

        await using DocumentContent? content = await Source(handler).GetContentAsync(Context(), "1.0.md");

        using var reader = new StreamReader(content!.Content);
        Assert.Multiple(async () =>
        {
            Assert.That(await reader.ReadToEndAsync(), Is.EqualTo("# 1.0"));
            Assert.That(content.Metadata.Id, Is.EqualTo("1.0.md"));
            Assert.That(content.Metadata.Size, Is.EqualTo(bytes.Length));
            Assert.That(content.Metadata.Version, Is.EqualTo("b1"));
            Assert.That(content.Metadata.Modified, Is.EqualTo(new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.Zero)));

            Assert.That(handler.Requests[0].RequestUri!.Query, Does.Contain("path=%2Fdocs%2Frelease-notes%2F1.0.md").And.Contain("versionDescriptor.version=main"));
            Assert.That(handler.Requests[1].RequestUri!.AbsolutePath, Does.EndWith("/_apis/git/repositories/docs-repo/blobs/b1"));
            Assert.That(handler.Requests[1].RequestUri!.Query, Does.Contain("$format=octetstream"));
            Assert.That(handler.Requests, Has.All.Matches<HttpRequestMessage>(request => request.Headers.Authorization != null));
        });
    }

    [TestCase("../secret.md")]
    [TestCase("/docs/release-notes/1.0.md")]
    [TestCase("a\\b.md")]
    [TestCase(".hidden.md")]
    [TestCase("archive/0.9.md")]
    [TestCase("logo.svg")]
    [TestCase("")]
    public async Task GetContentAsync_RejectsUnsafeOrDisallowedIds_WithoutRequests(string documentId)
    {
        var handler = new FakeHttpMessageHandler(_ => throw new AssertionException("No request expected."));

        Assert.That(await Source(handler).GetContentAsync(Context(), documentId), Is.Null);
    }

    [Test]
    public async Task GetContentAsync_ReturnsNull_ForMissingItemsAndFolders()
    {
        var missing = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        var folder = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json("""{ "objectId": "t1", "gitObjectType": "tree", "path": "/docs/release-notes/x.md", "isFolder": true }"""));

        Assert.Multiple(async () =>
        {
            Assert.That(await Source(missing).GetContentAsync(Context(), "missing.md"), Is.Null);
            Assert.That(await Source(folder).GetContentAsync(Context(), "x.md"), Is.Null);
            Assert.That(folder.Requests, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void GetContentAsync_ReportsRefusedAccess()
    {
        var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));

        Assert.ThrowsAsync<DocumentSourceException>(() => Source(handler).GetContentAsync(Context(), "1.0.md"));
    }

    [Test]
    public async Task DisposingContent_DisposesTheHttpResponse()
    {
        var handler = new FakeHttpMessageHandler(request => request.RequestUri!.AbsolutePath.Contains("/blobs/")
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new TrackingContent() }
            : FakeHttpMessageHandler.Json("""{ "objectId": "b1", "gitObjectType": "blob", "path": "/docs/release-notes/1.0.md" }"""));

        DocumentContent? content = await Source(handler).GetContentAsync(Context(), "1.0.md");
        await content!.DisposeAsync();

        Assert.That(((TrackingContent)handler.Responses[1].Content).Disposed, Is.True);
    }

    private static AzureDevOpsDocumentSource Source(HttpMessageHandler handler) => new(new FakeHttpClientFactory(handler));

    private static DocumentSourceContext Context(Dictionary<string, string?>? overrides = null)
    {
        var settings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["Organization"] = "my-org",
            ["Project"] = "My Project",
            ["Repository"] = "docs-repo",
            ["Branch"] = "main",
            ["Path"] = "docs/release-notes/",
            ["PersonalAccessToken"] = Token,
        };

        foreach ((string key, string? value) in overrides ?? [])
        {
            settings[key] = value;
        }

        return new DocumentSourceContext("releaseNotes", settings, [".md"]);
    }

    private sealed class TrackingContent : HttpContent
    {
        public bool Disposed { get; private set; }

        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context) => stream.WriteAsync(new byte[] { 1 }).AsTask();

        protected override bool TryComputeLength(out long length)
        {
            length = 1;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }
}
