using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Umbraco.Cms.Web.Common.Authorization;
using Umbraco.Community.DocumentHub.Authorization;

namespace Umbraco.Community.DocumentHub.Tests.Authorization;

[TestFixture]
public class DocumentHubAuthorizationOptionsTests
{
    [Test]
    public void AddsAccessPolicy_BasedOnBackOfficeAccess()
    {
        var options = new AuthorizationOptions();
        options.AddPolicy(AuthorizationPolicies.BackOfficeAccess, policy => policy.AddAuthenticationSchemes("backoffice").RequireAuthenticatedUser());

        new DocumentHubAuthorizationOptions().PostConfigure(null, options);

        AuthorizationPolicy? policy = options.GetPolicy(DocumentHubAuthorizationPolicies.Access);
        Assert.Multiple(() =>
        {
            Assert.That(policy, Is.Not.Null);
            Assert.That(policy!.AuthenticationSchemes, Is.EqualTo(new[] { "backoffice" }));
            Assert.That(policy.Requirements, Has.Some.InstanceOf<DenyAnonymousAuthorizationRequirement>());
        });
    }

    [Test]
    public void KeepsPolicyRegisteredByApplication()
    {
        var options = new AuthorizationOptions();
        AuthorizationPolicy custom = new AuthorizationPolicyBuilder().RequireRole("editors").Build();
        options.AddPolicy(DocumentHubAuthorizationPolicies.Access, custom);

        new DocumentHubAuthorizationOptions().PostConfigure(null, options);

        Assert.That(options.GetPolicy(DocumentHubAuthorizationPolicies.Access), Is.SameAs(custom));
    }

    [Test]
    public void Throws_WhenBackOfficeAccessPolicyIsMissing()
    {
        Assert.Throws<InvalidOperationException>(() => new DocumentHubAuthorizationOptions().PostConfigure(null, new AuthorizationOptions()));
    }
}
