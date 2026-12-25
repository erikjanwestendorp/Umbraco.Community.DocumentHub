using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Umbraco.Community.DocumentHub.Api.Filters;
using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Tests.Api;

[TestFixture]
public class DocumentHubExceptionFilterTests
{
    [Test]
    public void ConfigurationErrors_Become500_WithoutDetails()
    {
        var exception = new OptionsValidationException(string.Empty, typeof(DocumentHubOptions), ["Umbraco:DocumentHub:Collections:0:Source 'x' is unknown"]);

        ExceptionContext context = Handle(exception);

        AssertProblem(context, StatusCodes.Status500InternalServerError, notContaining: "Collections:0");
    }

    [Test]
    public void SourceErrors_Become502_WithoutDetails()
    {
        ExceptionContext context = Handle(new DocumentSourceException(@"The directory 'C:\secret\path' does not exist."));

        AssertProblem(context, StatusCodes.Status502BadGateway, notContaining: "secret");
    }

    [Test]
    public void TooLargeDocuments_Become413()
    {
        ExceptionContext context = Handle(new DocumentTooLargeException(1024));

        AssertProblem(context, StatusCodes.Status413PayloadTooLarge, notContaining: "secret");
        Assert.That(((ProblemDetails)((ObjectResult)context.Result!).Value!).Detail, Does.Contain("1024 bytes"));
    }

    [Test]
    public void OtherErrors_AreNotHandled()
    {
        ExceptionContext context = Handle(new InvalidOperationException("boom"));

        Assert.That(context.ExceptionHandled, Is.False);
    }

    private static ExceptionContext Handle(Exception exception)
    {
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        var context = new ExceptionContext(actionContext, []) { Exception = exception };
        new DocumentHubExceptionFilter(NullLogger<DocumentHubExceptionFilter>.Instance).OnException(context);
        return context;
    }

    private static void AssertProblem(ExceptionContext context, int statusCode, string notContaining)
    {
        var result = (ObjectResult)context.Result!;
        var problem = (ProblemDetails)result.Value!;
        Assert.Multiple(() =>
        {
            Assert.That(context.ExceptionHandled, Is.True);
            Assert.That(result.StatusCode, Is.EqualTo(statusCode));
            Assert.That(problem.Status, Is.EqualTo(statusCode));
            Assert.That(problem.Type, Does.StartWith("https://tools.ietf.org/html/rfc9110#"));
            Assert.That(problem.Title, Is.Not.Empty);
            Assert.That(problem.Detail, Does.Not.Contain(notContaining));
        });
    }
}
