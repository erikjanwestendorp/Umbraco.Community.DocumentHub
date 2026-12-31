using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.SwaggerGen;
using Umbraco.Cms.Api.Common.OpenApi;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Community.DocumentHub.Api.Filters;
using Umbraco.Community.DocumentHub.Api.OpenApi;
using Umbraco.Community.DocumentHub.Authorization;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Community.DocumentHub.Notifications;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Sources.AzureDevOps;
using Umbraco.Community.DocumentHub.Sources.FileSystem;
using Umbraco.Community.DocumentHub.Sources.GitHub;
using Umbraco.Community.DocumentHub.Sources.Media;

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
        builder.AddDocumentSource<AzureDevOpsDocumentSource>();
        builder.AddDocumentSource<GitHubDocumentSource>();
        builder.AddDocumentSource<MediaDocumentSource>();

        // Redirects are not followed: Azure DevOps redirects an unauthenticated request to its sign-in page, and the
        // token must never be sent anywhere else. Timeouts surface as a failing source (502).
        builder.Services
            .AddHttpClient(AzureDevOpsDocumentSource.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(30))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        builder.Services
            .AddHttpClient(GitHubDocumentSource.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(30))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });

        // Management API
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IPostConfigureOptions<AuthorizationOptions>, DocumentHubAuthorizationOptions>());
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IConfigureOptions<SwaggerGenOptions>, DocumentHubSwaggerGenOptions>());
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IOperationIdHandler, DocumentHubOperationIdHandler>());
        builder.Services.TryAddScoped<DocumentHubExceptionFilter>();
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
