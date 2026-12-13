using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Web.Common.Authorization;

namespace Umbraco.Community.DocumentHub.Authorization;

/// <summary>
/// Adds the <see cref="DocumentHubAuthorizationPolicies.Access"/> policy, based on Umbraco's backoffice access policy,
/// unless the application registered its own policy with that name.
/// </summary>
internal sealed class DocumentHubAuthorizationOptions : IPostConfigureOptions<AuthorizationOptions>
{
    public void PostConfigure(string? name, AuthorizationOptions options)
    {
        if (options.GetPolicy(DocumentHubAuthorizationPolicies.Access) is not null)
        {
            return;
        }

        AuthorizationPolicy backOfficeAccess = options.GetPolicy(AuthorizationPolicies.BackOfficeAccess)
            ?? throw new InvalidOperationException($"Umbraco's '{AuthorizationPolicies.BackOfficeAccess}' authorization policy is not registered.");

        options.AddPolicy(DocumentHubAuthorizationPolicies.Access, new AuthorizationPolicyBuilder(backOfficeAccess).Build());
    }
}
