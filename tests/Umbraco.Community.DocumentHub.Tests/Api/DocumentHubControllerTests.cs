using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Community.DocumentHub.Api.Controllers;
using Umbraco.Community.DocumentHub.Api.Models;
using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Api;

[TestFixture]
public class DocumentHubControllerTests
{
    private RecordingDocumentSource _source = null!;
    private DocumentHubController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        (var service, _source) = DocumentHubTestServices.Create(new()
        {
            ["Umbraco:DocumentHub:Collections:1:Settings:Token"] = "secret-token",
        });
        _controller = new DocumentHubController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
    }

    [Test]
    public void GetConfiguration_ReturnsTitleIconAndCollections_WithoutSourceSettings()
    {
        DocumentHubConfigurationResponseModel model = _controller.GetConfiguration().Value!;

        Assert.Multiple(() =>
        {
            Assert.That(model.Title, Is.EqualTo("Documentation"));
            Assert.That(model.Icon, Is.EqualTo("icon-book-alt"));
            Assert.That(model.Collections.Select(collection => collection.Alias), Is.EqualTo(new[] { "releaseNotes", "userGuides" }));
            Assert.That(model.Collections[0].SortBy, Is.EqualTo(DocumentSortField.Modified));
            Assert.That(model.Collections[0].SortDirection, Is.EqualTo(DocumentSortDirection.Descending));
            Assert.That(typeof(DocumentCollectionResponseModel).GetProperties().Select(property => property.Name),
                Has.None.EqualTo("Settings").And.None.EqualTo("Source"));
        });
    }

    [Test]
    public async Task GetDocuments_ReturnsDocuments_AndOnlySafeSourceUrls()
    {
        _source.DocumentsByCollection["userGuides"] =
        [
            RecordingDocumentSource.Document("guide.md", sourceUrl: new Uri("https://dev.azure.com/org/project")),
            RecordingDocumentSource.Document("script.md", sourceUrl: new Uri("javascript:alert(1)")),
        ];

        DocumentListResponseModel model = (await _controller.GetDocuments("userGuides", null, null, null, CancellationToken.None)).Value!;

        Assert.Multiple(() =>
        {
            Assert.That(model.Total, Is.EqualTo(2));
            Assert.That(model.Items.Single(item => item.Id == "guide.md").SourceUrl, Is.EqualTo("https://dev.azure.com/org/project"));
            Assert.That(model.Items.Single(item => item.Id == "script.md").SourceUrl, Is.Null);
        });
    }

    [Test]
    public async Task GetDocuments_FiltersAndSorts_WithTotalOfFilteredDocuments()
    {
        _source.DocumentsByCollection["userGuides"] =
        [
            RecordingDocumentSource.Document("guide-b.md", displayName: "Editing"),
            RecordingDocumentSource.Document("guide-a.md", displayName: "Publishing"),
            RecordingDocumentSource.Document("other.md", displayName: "Media"),
        ];

        DocumentListResponseModel model = (await _controller.GetDocuments(
            "userGuides", " GUIDE ", DocumentSortField.FileName, DocumentSortDirection.Descending, CancellationToken.None)).Value!;

        Assert.Multiple(() =>
        {
            Assert.That(model.Total, Is.EqualTo(2));
            Assert.That(model.Items.Select(item => item.Id), Is.EqualTo(new[] { "guide-b.md", "guide-a.md" }));
        });
    }

    [Test]
    public async Task GetDocuments_Returns400_ForTooLongFilter()
    {
        ActionResult<DocumentListResponseModel> result = await _controller.GetDocuments(
            "userGuides", new string('a', DocumentListQuery.MaxFilterLength + 1), null, null, CancellationToken.None);

        AssertProblem(result.Result, StatusCodes.Status400BadRequest, "Filter too long");
        Assert.That(_source.Contexts, Is.Empty);
    }

    [Test]
    public void EntityTag_ChangesWithMimeTypeSizeAndModified()
    {
        Umbraco.Community.DocumentHub.Sources.DocumentMetadata document = RecordingDocumentSource.Document("guide.md") with
        {
            Size = 10,
            Modified = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        };

        string original = DocumentHubController.CreateEntityTag(document).Tag.ToString();

        Assert.Multiple(() =>
        {
            Assert.That(DocumentHubController.CreateEntityTag(document).Tag.ToString(), Is.EqualTo(original));
            Assert.That(DocumentHubController.CreateEntityTag(document with { MimeType = "text/plain" }).Tag.ToString(), Is.Not.EqualTo(original));
            Assert.That(DocumentHubController.CreateEntityTag(document with { Size = 11 }).Tag.ToString(), Is.Not.EqualTo(original));
            Assert.That(DocumentHubController.CreateEntityTag(document with { Modified = DateTimeOffset.UnixEpoch }).Tag.ToString(), Is.Not.EqualTo(original));
        });
    }

    [Test]
    public async Task GetDocuments_Returns404_ForUnknownCollection()
    {
        ActionResult<DocumentListResponseModel> result = await _controller.GetDocuments("unknown", null, null, null, CancellationToken.None);

        AssertProblem(result.Result, StatusCodes.Status404NotFound, "Collection not found");
    }

    [Test]
    public async Task GetDocumentContent_ReturnsInlineFile_WithMimeTypeAndSecurityHeaders()
    {
        _source.DocumentsByCollection["userGuides"] = [RecordingDocumentSource.Document("guide.md")];

        IActionResult result = await _controller.GetDocumentContent("userGuides", "guide.md", CancellationToken.None);

        var file = (FileStreamResult)result;
        using var reader = new StreamReader(file.FileStream, Encoding.UTF8);
        IHeaderDictionary headers = _controller.Response.Headers;
        Assert.Multiple(() =>
        {
            Assert.That(file.ContentType, Is.EqualTo("text/markdown"));
            Assert.That(reader.ReadToEnd(), Is.EqualTo("content of guide.md"));
            Assert.That(headers.ContentDisposition.ToString(), Does.StartWith("inline").And.Contain("guide.md"));
            Assert.That(headers.XContentTypeOptions.ToString(), Is.EqualTo("nosniff"));
            Assert.That(headers.ContentSecurityPolicy.ToString(), Is.EqualTo("default-src 'none'; sandbox"));
            Assert.That(file.EntityTag, Is.Not.Null);
            Assert.That(file.EntityTag!.IsWeak, Is.True);
        });
    }

    [Test]
    public async Task GetDocumentContent_Returns404_ForDocumentOfOtherCollection()
    {
        _source.DocumentsByCollection["releaseNotes"] = [RecordingDocumentSource.Document("secret.md")];

        IActionResult result = await _controller.GetDocumentContent("userGuides", "secret.md", CancellationToken.None);

        AssertProblem(result, StatusCodes.Status404NotFound, "Document not found");
    }

    private static void AssertProblem(IActionResult? result, int statusCode, string title)
    {
        var objectResult = (ObjectResult)result!;
        var problem = (ProblemDetails)objectResult.Value!;
        Assert.Multiple(() =>
        {
            Assert.That(objectResult.StatusCode, Is.EqualTo(statusCode));
            Assert.That(problem.Title, Is.EqualTo(title));
        });
    }
}
