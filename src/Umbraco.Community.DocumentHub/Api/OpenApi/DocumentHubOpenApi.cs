using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Api.Common.OpenApi;
using Umbraco.Cms.Api.Management.OpenApi;
using Umbraco.Cms.Core.DependencyInjection;

namespace Umbraco.Community.DocumentHub.Api.OpenApi;

/// <summary>
/// Registers the DocumentHub OpenAPI document (OpenAPI UI: <c>/umbraco/openapi</c>, document <c>documenthub</c>).
/// </summary>
internal static class DocumentHubOpenApi
{
    /// <summary>
    /// Adds the document once, with Umbraco's defaults (endpoints filtered by <c>[MapToApi]</c>, Management API style
    /// operation IDs) and the backoffice authentication requirement.
    /// </summary>
    /// <param name="builder">The Umbraco builder.</param>
    public static void AddDocumentHubOpenApi(this IUmbracoBuilder builder)
    {
        if (builder.Services.Any(descriptor => descriptor.ServiceType == typeof(DocumentHubOpenApiMarker)))
        {
            return;
        }

        builder.Services.AddSingleton<DocumentHubOpenApiMarker>();
        builder.AddBackOfficeOpenApiDocument(DocumentHubApi.Name, document => document
            .WithTitle("DocumentHub Management API")
            .WithBackOfficeAuthentication());
    }

    private sealed class DocumentHubOpenApiMarker;
}
