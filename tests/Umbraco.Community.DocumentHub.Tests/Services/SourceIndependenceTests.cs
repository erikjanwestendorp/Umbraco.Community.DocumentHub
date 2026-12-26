using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Umbraco.Community.DocumentHub.DependencyInjection;
using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Sources.AzureDevOps;
using Umbraco.Community.DocumentHub.Sources.FileSystem;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Services;

/// <summary>
/// The same document served by different sources must look the same to the API and the viewers: collections differ in
/// configuration only, and the source never decides how a document is shown.
/// </summary>
[TestFixture]
public class SourceIndependenceTests
{
    private const string Markdown = "# Release 1.0\n\nFirst release.\n";

    private string _contentRoot = null!;
    private FakeHttpMessageHandler _azureDevOps = null!;
    private IDocumentHubService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _contentRoot = Directory.CreateTempSubdirectory("documenthub-tests-").FullName;
        string guides = Directory.CreateDirectory(Path.Combine(_contentRoot, "Documentation")).FullName;
        File.WriteAllText(Path.Combine(guides, "1.0.md"), Markdown);
        File.WriteAllBytes(Path.Combine(guides, "manual.pdf"), Encoding.ASCII.GetBytes("%PDF-1.7"));

        _azureDevOps = new FakeHttpMessageHandler(request =>
        {
            string uri = request.RequestUri!.AbsoluteUri;
            if (uri.Contains("/blobs/"))
            {
                return FakeHttpMessageHandler.Bytes(Encoding.UTF8.GetBytes(Markdown));
            }

            return uri.Contains("scopePath=")
                ? FakeHttpMessageHandler.Json("""{ "value": [ { "objectId": "b1", "gitObjectType": "blob", "path": "/docs/1.0.md" } ] }""")
                : FakeHttpMessageHandler.Json("""{ "objectId": "b1", "gitObjectType": "blob", "path": "/docs/1.0.md" }""");
        });

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Umbraco:DocumentHub:Collections:0:Alias"] = "userGuides",
            ["Umbraco:DocumentHub:Collections:0:Name"] = "User guides",
            ["Umbraco:DocumentHub:Collections:0:Source"] = "fileSystem",
            ["Umbraco:DocumentHub:Collections:0:Settings:Path"] = "Documentation",
            ["Umbraco:DocumentHub:Collections:0:FileExtensions:0"] = ".md",
            ["Umbraco:DocumentHub:Collections:0:FileExtensions:1"] = ".pdf",
            ["Umbraco:DocumentHub:Collections:1:Alias"] = "releaseNotes",
            ["Umbraco:DocumentHub:Collections:1:Name"] = "Release notes",
            ["Umbraco:DocumentHub:Collections:1:Source"] = "azureDevOps",
            ["Umbraco:DocumentHub:Collections:1:Settings:Organization"] = "my-org",
            ["Umbraco:DocumentHub:Collections:1:Settings:Project"] = "my-project",
            ["Umbraco:DocumentHub:Collections:1:Settings:Repository"] = "docs",
            ["Umbraco:DocumentHub:Collections:1:Settings:Path"] = "/docs",
            ["Umbraco:DocumentHub:Collections:1:FileExtensions:0"] = ".md",
        }).Build();

        var services = new ServiceCollection();
        services.AddDocumentHub(configuration);
        services.AddSingleton<IHostEnvironment>(new FakeHostEnvironment(_contentRoot));
        services.AddSingleton<IHttpClientFactory>(new FakeHttpClientFactory(_azureDevOps));
        services.AddDocumentSource<FileSystemDocumentSource>();
        services.AddDocumentSource<AzureDevOpsDocumentSource>();

        _service = services.BuildServiceProvider().GetRequiredService<IDocumentHubService>();
    }

    [TearDown]
    public void TearDown()
    {
        _azureDevOps.Dispose();
        Directory.Delete(_contentRoot, recursive: true);
    }

    [Test]
    public async Task SameMarkdownDocument_HasTheSameShape_InEverySource()
    {
        DocumentMetadata local = (await _service.GetDocumentsAsync("userGuides"))!.Single(document => document.Id == "1.0.md");
        DocumentMetadata remote = (await _service.GetDocumentsAsync("releaseNotes"))!.Single();

        Assert.Multiple(() =>
        {
            Assert.That(remote.Id, Is.EqualTo(local.Id));
            Assert.That(remote.FileName, Is.EqualTo(local.FileName));
            Assert.That(remote.DisplayName, Is.EqualTo(local.DisplayName));
            Assert.That(remote.MimeType, Is.EqualTo(local.MimeType).And.EqualTo(DocumentMimeTypes.Markdown));
        });
    }

    [Test]
    public async Task SameMarkdownDocument_HasTheSameContent_InEverySource()
    {
        Assert.That(await ReadAsync("releaseNotes", "1.0.md"), Is.EqualTo(await ReadAsync("userGuides", "1.0.md")).And.EqualTo(Markdown));
    }

    [Test]
    public async Task DocumentIds_AreOnlyResolvedWithinTheirOwnCollection()
    {
        Assert.Multiple(async () =>
        {
            Assert.That(await _service.GetContentAsync("releaseNotes", "manual.pdf"), Is.Null, "extension not allowed in releaseNotes");
            Assert.That(await _service.GetContentAsync("userGuides", "../Documentation/1.0.md"), Is.Null, "traversal");
            Assert.That(await _service.GetContentAsync("releaseNotes", "../1.0.md"), Is.Null, "traversal");
            Assert.That(await _service.GetContentAsync("unknown", "1.0.md"), Is.Null, "unknown collection");
        });

        Assert.That(_azureDevOps.Requests.Where(request => !request.RequestUri!.Query.Contains("scopePath=")), Is.Empty,
            "invalid IDs never reach Azure DevOps");
    }

    [Test]
    public async Task CustomSource_IsUsedByConfigurationOnly()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Umbraco:DocumentHub:Collections:0:Alias"] = "wiki",
            ["Umbraco:DocumentHub:Collections:0:Name"] = "Wiki",
            ["Umbraco:DocumentHub:Collections:0:Source"] = "memory",
            ["Umbraco:DocumentHub:Collections:0:FileExtensions:0"] = ".md",
        }).Build();

        var services = new ServiceCollection();
        services.AddDocumentHub(configuration);
        services.AddDocumentSource<MemorySource>();
        IDocumentHubService service = services.BuildServiceProvider().GetRequiredService<IDocumentHubService>();

        IReadOnlyList<DocumentMetadata>? documents = await service.GetDocumentsAsync("wiki");

        Assert.That(documents!.Select(document => document.MimeType), Is.EqualTo(new[] { DocumentMimeTypes.Markdown }));
    }

    private async Task<string> ReadAsync(string collectionAlias, string documentId)
    {
        await using DocumentContent content = (await _service.GetContentAsync(collectionAlias, documentId))!;
        using var reader = new StreamReader(content.Content, Encoding.UTF8);
        return await reader.ReadToEndAsync();
    }

    private sealed class MemorySource : IDocumentSource
    {
        private static readonly DocumentMetadata Page = new()
        {
            Id = "home.md",
            FileName = "home.md",
            DisplayName = "home",
            MimeType = DocumentMimeTypes.GetMimeType("home.md"),
        };

        public string Alias => "memory";

        public Task<IReadOnlyList<DocumentMetadata>> GetDocumentsAsync(DocumentSourceContext context, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<DocumentMetadata>>([Page]);

        public Task<DocumentContent?> GetContentAsync(DocumentSourceContext context, string documentId, CancellationToken cancellationToken = default)
            => Task.FromResult<DocumentContent?>(documentId == Page.Id ? new DocumentContent(Page, new MemoryStream(Encoding.UTF8.GetBytes("# Home"))) : null);
    }
}
