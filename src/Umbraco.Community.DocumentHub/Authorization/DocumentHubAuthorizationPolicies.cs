namespace Umbraco.Community.DocumentHub.Authorization;

/// <summary>
/// The authorization policies of the DocumentHub Management API.
/// </summary>
public static class DocumentHubAuthorizationPolicies
{
    /// <summary>
    /// Grants read access to DocumentHub collections and documents. By default every authenticated backoffice user
    /// (Umbraco's <c>BackOfficeAccess</c> policy). Register a policy with this name yourself to restrict access further.
    /// </summary>
    public const string Access = "DocumentHub.Access";
}
