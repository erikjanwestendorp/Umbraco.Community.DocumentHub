using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Community.DocumentHub.Configuration;

namespace Umbraco.Community.DocumentHub.Notifications;

/// <summary>
/// Validates the DocumentHub configuration when Umbraco starts and logs any errors, without stopping the site.
/// </summary>
internal sealed class DocumentHubConfigurationLogger : INotificationHandler<UmbracoApplicationStartingNotification>
{
    private readonly IOptionsMonitor<DocumentHubOptions> _options;
    private readonly ILogger<DocumentHubConfigurationLogger> _logger;

    public DocumentHubConfigurationLogger(IOptionsMonitor<DocumentHubOptions> options, ILogger<DocumentHubConfigurationLogger> logger)
    {
        _options = options;
        _logger = logger;
    }

    public void Handle(UmbracoApplicationStartingNotification notification)
    {
        try
        {
            DocumentHubOptions options = _options.CurrentValue;
            _logger.LogInformation("DocumentHub configured with {CollectionCount} collection(s).", options.Collections.Count);
        }
        catch (OptionsValidationException exception)
        {
            foreach (string failure in exception.Failures)
            {
                _logger.LogError("DocumentHub configuration error: {Failure}", failure);
            }
        }
    }
}
