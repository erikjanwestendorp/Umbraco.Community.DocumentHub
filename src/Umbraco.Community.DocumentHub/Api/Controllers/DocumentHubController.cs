using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Umbraco.Community.DocumentHub.Api.Models;
using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Api.Controllers;

/// <summary>
/// Read-only access to DocumentHub collections and documents.
/// </summary>
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Document Hub")]
public sealed class DocumentHubController : DocumentHubControllerBase
{
    private readonly IDocumentHubService _documentHubService;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentHubController"/> class.
    /// </summary>
    /// <param name="documentHubService">The document hub service.</param>
    public DocumentHubController(IDocumentHubService documentHubService) => _documentHubService = documentHubService;

    /// <summary>
    /// Gets the header title and icon and the configured collections.
    /// </summary>
    /// <returns>The configuration.</returns>
    [HttpGet("configuration")]
    [ProducesResponseType<DocumentHubConfigurationResponseModel>(StatusCodes.Status200OK)]
    public ActionResult<DocumentHubConfigurationResponseModel> GetConfiguration()
    {
        DocumentHubOptions options = _documentHubService.GetConfiguration();

        return new DocumentHubConfigurationResponseModel
        {
            Title = options.Title,
            Icon = options.Icon,
            Collections = options.Collections
                .Select(collection => new DocumentCollectionResponseModel
                {
                    Alias = collection.Alias,
                    Name = collection.Name,
                    SortBy = collection.SortBy,
                    SortDirection = collection.SortDirection,
                })
                .ToList(),
        };
    }

    /// <summary>
    /// Lists the documents of a collection, optionally filtered, in the requested or the collection's default sort order.
    /// </summary>
    /// <param name="collectionAlias">The alias of the collection.</param>
    /// <param name="filter">Text the display name or file name must contain, ignoring case.</param>
    /// <param name="sortBy">The field to sort on. Defaults to the collection's configuration.</param>
    /// <param name="sortDirection">The sort direction. Defaults to the collection's configuration.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The documents.</returns>
    [HttpGet("collection/{collectionAlias}/document")]
    [ProducesResponseType<DocumentListResponseModel>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DocumentListResponseModel>> GetDocuments(
        string collectionAlias,
        [FromQuery] string? filter,
        [FromQuery] DocumentSortField? sortBy,
        [FromQuery] DocumentSortDirection? sortDirection,
        CancellationToken cancellationToken)
    {
        if (filter?.Length > DocumentListQuery.MaxFilterLength)
        {
            return Problem(
                title: "Filter too long",
                detail: $"The filter can be at most {DocumentListQuery.MaxFilterLength} characters.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var query = new DocumentListQuery { Filter = filter, SortBy = sortBy, SortDirection = sortDirection };
        IReadOnlyList<DocumentMetadata>? documents = await _documentHubService.GetDocumentsAsync(collectionAlias, query, cancellationToken);
        if (documents is null)
        {
            return CollectionNotFound(collectionAlias);
        }

        return new DocumentListResponseModel
        {
            Total = documents.Count,
            Items = documents.Select(ToResponseModel).ToList(),
        };
    }

    /// <summary>
    /// Gets the raw content of a document, with its MIME type.
    /// </summary>
    /// <param name="collectionAlias">The alias of the collection.</param>
    /// <param name="id">The document ID, as returned by the document list.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The document content.</returns>
    [HttpGet("collection/{collectionAlias}/document/content")]
    [Produces("application/octet-stream", "application/json")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> GetDocumentContent(string collectionAlias, [FromQuery] string id, CancellationToken cancellationToken)
    {
        DocumentContent? content = await _documentHubService.GetContentAsync(collectionAlias, id, cancellationToken);
        if (content is null)
        {
            return Problem(
                title: "Document not found",
                detail: $"No document with ID '{id}' exists in collection '{collectionAlias}'.",
                statusCode: StatusCodes.Status404NotFound);
        }

        DocumentMetadata metadata = content.Metadata;

        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(metadata.FileName);
        Response.Headers.ContentDisposition = disposition.ToString();
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, no-cache";
        // Content is data, never a page: when opened directly, nothing in it may run or load anything.
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";

        // The stream is disposed by the result once the response has been written.
        return new FileStreamResult(content.Content, metadata.MimeType)
        {
            LastModified = metadata.Modified,
            EntityTag = CreateEntityTag(metadata),
            EnableRangeProcessing = true,
        };
    }

    /// <summary>
    /// A weak validator over everything that changes the response, including the MIME type: with only Last-Modified, a
    /// browser would reuse a cached response with an outdated Content-Type after the MIME mapping changes.
    /// </summary>
    internal static EntityTagHeaderValue CreateEntityTag(DocumentMetadata metadata)
    {
        string value = string.Join('\n', metadata.Id, metadata.MimeType, metadata.Size, metadata.Modified?.ToUnixTimeMilliseconds(), metadata.Version);
        byte[] hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value));
        return new EntityTagHeaderValue("\"" + Convert.ToHexString(hash, 0, 16) + "\"", isWeak: true);
    }

    private ObjectResult CollectionNotFound(string collectionAlias)
        => Problem(
            title: "Collection not found",
            detail: $"No collection with alias '{collectionAlias}' is configured.",
            statusCode: StatusCodes.Status404NotFound);

    private static DocumentResponseModel ToResponseModel(DocumentMetadata document) => new()
    {
        Id = document.Id,
        FileName = document.FileName,
        DisplayName = document.DisplayName,
        MimeType = document.MimeType,
        Size = document.Size,
        Created = document.Created,
        Modified = document.Modified,
        SourceUrl = document.SourceUrl is { IsAbsoluteUri: true } url && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp)
            ? url.AbsoluteUri
            : null,
    };
}
