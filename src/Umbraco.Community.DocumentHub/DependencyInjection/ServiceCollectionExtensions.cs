using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.DependencyInjection;

/// <summary>
/// Registers the DocumentHub services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the DocumentHub core services and binds <see cref="DocumentHubOptions"/> from the <c>Umbraco:DocumentHub</c> section.
    /// Calling this more than once has no further effect.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddDocumentHub(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        if (services.Any(descriptor => descriptor.ServiceType == typeof(DocumentHubMarker)))
        {
            return services;
        }

        services.AddSingleton<DocumentHubMarker>();

        // Options are validated when first used, not on start-up: a configuration error must not take the whole site down.
        services.AddOptions<DocumentHubOptions>()
            .Bind(configuration.GetSection(Constants.ConfigurationSection));
        services.AddSingleton<IPostConfigureOptions<DocumentHubOptions>>(new SettingReferenceResolver(configuration));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<DocumentHubOptions>, DocumentHubOptionsValidator>());

        services.TryAddSingleton<IDocumentSourceRegistry, DocumentSourceRegistry>();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<DocumentListCache>();
        services.TryAddSingleton<IDocumentHubService, DocumentHubService>();

        return services;
    }

    /// <summary>
    /// Registers a document source. Its <see cref="IDocumentSource.Alias"/> must be unique.
    /// </summary>
    /// <typeparam name="TSource">The source implementation.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddDocumentSource<TSource>(this IServiceCollection services)
        where TSource : class, IDocumentSource
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDocumentSource, TSource>());
        return services;
    }

    private sealed class DocumentHubMarker;
}
