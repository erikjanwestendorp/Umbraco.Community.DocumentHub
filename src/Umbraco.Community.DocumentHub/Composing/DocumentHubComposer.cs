using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Community.DocumentHub.DependencyInjection;

namespace Umbraco.Community.DocumentHub.Composing;

/// <summary>
/// Registers DocumentHub when Umbraco starts.
/// </summary>
public sealed class DocumentHubComposer : IComposer
{
    /// <inheritdoc />
    public void Compose(IUmbracoBuilder builder) => builder.AddDocumentHub();
}
