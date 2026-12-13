using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Api.Filters;

/// <summary>
/// Converts configuration and source failures into problem details without exposing internal details such as paths.
/// The full error is logged.
/// </summary>
internal sealed class DocumentHubExceptionFilter : IExceptionFilter
{
    private readonly ILogger<DocumentHubExceptionFilter> _logger;

    public DocumentHubExceptionFilter(ILogger<DocumentHubExceptionFilter> logger) => _logger = logger;

    public void OnException(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case OptionsValidationException exception:
                _logger.LogError("DocumentHub configuration is invalid: {Failures}", string.Join(" ", exception.Failures));
                context.Result = Problem(
                    StatusCodes.Status500InternalServerError,
                    "DocumentHub configuration is invalid",
                    "The DocumentHub configuration contains errors. See the Umbraco log for details.");
                context.ExceptionHandled = true;
                break;

            case DocumentSourceException exception:
                _logger.LogError(exception, "DocumentHub document source failed: {Message}", exception.Message);
                context.Result = Problem(
                    StatusCodes.Status502BadGateway,
                    "Document source failed",
                    "The documents could not be read from their source. See the Umbraco log for details.");
                context.ExceptionHandled = true;
                break;
        }
    }

    private static ObjectResult Problem(int statusCode, string title, string detail)
        => new(new ProblemDetails { Status = statusCode, Title = title, Detail = detail }) { StatusCode = statusCode };
}
