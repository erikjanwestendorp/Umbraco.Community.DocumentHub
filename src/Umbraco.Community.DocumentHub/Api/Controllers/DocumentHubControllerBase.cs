using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Common.Attributes;
using Umbraco.Cms.Api.Common.Filters;
using Umbraco.Cms.Web.Common.Routing;
using Umbraco.Community.DocumentHub.Api.Filters;
using Umbraco.Community.DocumentHub.Authorization;

namespace Umbraco.Community.DocumentHub.Api.Controllers;

/// <summary>
/// Base class of the DocumentHub Management API controllers: backoffice route, authorization policy, JSON options and error handling.
/// </summary>
[ApiController]
[BackOfficeRoute(DocumentHubApi.RouteTemplate)]
[Authorize(Policy = DocumentHubAuthorizationPolicies.Access)]
[MapToApi(DocumentHubApi.Name)]
[JsonOptionsName(Umbraco.Cms.Core.Constants.JsonOptionsNames.BackOffice)]
[ServiceFilter(typeof(DocumentHubExceptionFilter))]
[Produces("application/json")]
public abstract class DocumentHubControllerBase : ControllerBase
{
}
