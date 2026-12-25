using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Community.DocumentHub.Services;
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

            case DocumentTooLargeException exception:
                context.Result = Problem(
                    StatusCodes.Status413PayloadTooLarge,
                    "Document too large",
                    $"The document is larger than the maximum file size of {exception.MaxFileSize} bytes.");
                context.ExceptionHandled = true;
                break;

            // The message is logged, never returned. Sources must not put credentials in exception messages;
            // the configured settings are never logged by DocumentHub.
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

    // The type is required: the backoffice HTTP client only uses a problem body that has one, and shows a generic
    // message otherwise. These are the same RFC 9110 references ASP.NET Core uses for its own problem details.
    private static readonly Dictionary<int, string> ProblemTypes = new()
    {
        [StatusCodes.Status413PayloadTooLarge] = "https://tools.ietf.org/html/rfc9110#section-15.5.14",
        [StatusCodes.Status500InternalServerError] = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
        [StatusCodes.Status502BadGateway] = "https://tools.ietf.org/html/rfc9110#section-15.6.3",
    };

    private static ObjectResult Problem(int statusCode, string title, string detail)
        => new(new ProblemDetails { Type = ProblemTypes[statusCode], Status = statusCode, Title = title, Detail = detail })
        {
            StatusCode = statusCode,
            ContentTypes = { "application/problem+json" },
        };
}
