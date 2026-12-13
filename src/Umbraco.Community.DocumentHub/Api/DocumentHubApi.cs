namespace Umbraco.Community.DocumentHub.Api;

/// <summary>
/// Constants of the DocumentHub Management API.
/// </summary>
public static class DocumentHubApi
{
    /// <summary>
    /// The name of the API and of its OpenAPI (Swagger) document.
    /// </summary>
    public const string Name = "documenthub";

    /// <summary>
    /// The route template of the API, relative to the backoffice path (by default <c>/umbraco</c>).
    /// </summary>
    public const string RouteTemplate = "documenthub/api/v{version:apiVersion}";
}
