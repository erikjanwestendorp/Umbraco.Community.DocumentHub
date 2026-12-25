using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Community.DocumentHub.Api.Controllers;
using Umbraco.Community.DocumentHub.Authorization;

namespace Umbraco.Community.DocumentHub.Tests.Authorization;

/// <summary>
/// Unauthorized requests are rejected by ASP.NET Core before an action runs, as long as every endpoint requires the
/// DocumentHub access policy (which requires backoffice access, see <see cref="DocumentHubAuthorizationOptionsTests"/>).
/// </summary>
[TestFixture]
public class DocumentHubEndpointAuthorizationTests
{
    private static IEnumerable<Type> ControllerTypes() => typeof(DocumentHubControllerBase).Assembly.GetTypes()
        .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract);

    [Test]
    public void EveryController_DerivesFromTheBase_ThatRequiresTheAccessPolicy()
    {
        AuthorizeAttribute? authorize = typeof(DocumentHubControllerBase).GetCustomAttribute<AuthorizeAttribute>();

        Assert.Multiple(() =>
        {
            Assert.That(authorize?.Policy, Is.EqualTo(DocumentHubAuthorizationPolicies.Access));
            Assert.That(ControllerTypes(), Is.Not.Empty);
            Assert.That(ControllerTypes(), Has.All.Matches<Type>(type => type.IsSubclassOf(typeof(DocumentHubControllerBase))));
        });
    }

    [Test]
    public void NoEndpoint_AllowsAnonymousAccess()
    {
        IEnumerable<MemberInfo> members = ControllerTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Cast<MemberInfo>().Append(type));

        Assert.That(members.Where(member => member.IsDefined(typeof(AllowAnonymousAttribute), inherit: true)), Is.Empty);
    }
}
