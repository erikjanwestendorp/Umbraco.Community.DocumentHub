using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Community.DocumentHub.Notifications;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Sources.FileSystem;

namespace Umbraco.Community.DocumentHub.DependencyInjection;

/// <summary>
/// Registers DocumentHub with Umbraco.
/// </summary>
public static class UmbracoBuilderExtensions
{
    /// <summary>
    /// Adds DocumentHub and its built-in document sources. Called automatically by <see cref="Composing.DocumentHubComposer"/>; calling it again has no further effect.
    /// </summary>
    /// <param name="builder">The Umbraco builder.</param>
    /// <returns>The Umbraco builder.</returns>
    public static IUmbracoBuilder AddDocumentHub(this IUmbracoBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddDocumentHub(builder.Config);
        builder.AddDocumentSource<FileSystemDocumentSource>();
        builder.AddNotificationHandler<UmbracoApplicationStartingNotification, DocumentHubConfigurationLogger>();

        return builder;
    }

    /// <summary>
    /// Registers a document source. Its <see cref="IDocumentSource.Alias"/> must be unique.
    /// </summary>
    /// <typeparam name="TSource">The source implementation.</typeparam>
    /// <param name="builder">The Umbraco builder.</param>
    /// <returns>The Umbraco builder.</returns>
    public static IUmbracoBuilder AddDocumentSource<TSource>(this IUmbracoBuilder builder)
        where TSource : class, IDocumentSource
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddDocumentSource<TSource>();
        return builder;
    }
}
