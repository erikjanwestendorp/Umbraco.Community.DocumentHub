using Asp.Versioning;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using Umbraco.Cms.Api.Common.OpenApi;
using Umbraco.Cms.Api.Management.OpenApi;

namespace Umbraco.Community.DocumentHub.Api.OpenApi;

/// <summary>
/// Registers the DocumentHub OpenAPI document (Swagger UI: <c>/umbraco/swagger</c>, document <c>documenthub</c>).
/// </summary>
internal sealed class DocumentHubSwaggerGenOptions : IConfigureOptions<SwaggerGenOptions>
{
    public void Configure(SwaggerGenOptions options)
    {
        options.SwaggerDoc(DocumentHubApi.Name, new OpenApiInfo { Title = "DocumentHub Management API", Version = "1.0" });
        options.OperationFilter<DocumentHubSecurityRequirementsOperationFilter>();
    }
}

/// <summary>
/// Adds the backoffice authentication requirement to the DocumentHub operations in the OpenAPI document.
/// </summary>
internal sealed class DocumentHubSecurityRequirementsOperationFilter : BackOfficeSecurityRequirementsOperationFilterBase
{
    protected override string ApiName => DocumentHubApi.Name;
}

/// <summary>
/// Gives the DocumentHub operations Management API style operation IDs, such as <c>GetDocumentHubConfiguration</c>.
/// </summary>
internal sealed class DocumentHubOperationIdHandler : OperationIdHandler
{
    public DocumentHubOperationIdHandler(IOptions<ApiVersioningOptions> apiVersioningOptions)
        : base(apiVersioningOptions)
    {
    }

    protected override bool CanHandle(ApiDescription apiDescription, ControllerActionDescriptor controllerActionDescriptor)
        => controllerActionDescriptor.ControllerTypeInfo.Namespace?.StartsWith(typeof(DocumentHubOperationIdHandler).Namespace![..^".OpenApi".Length] + ".Controllers", StringComparison.Ordinal) is true;
}
