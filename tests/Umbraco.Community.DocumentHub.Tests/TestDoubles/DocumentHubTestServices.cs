using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Community.DocumentHub.DependencyInjection;
using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Tests.TestDoubles;

internal static class DocumentHubTestServices
{
    /// <summary>
    /// Two collections on the "memory" source: releaseNotes (sorted by modified, descending) and userGuides (default sort).
    /// </summary>
    public static (IDocumentHubService Service, RecordingDocumentSource Source) Create(Dictionary<string, string?>? overrides = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["Umbraco:DocumentHub:Collections:0:Alias"] = "releaseNotes",
            ["Umbraco:DocumentHub:Collections:0:Name"] = "Release notes",
            ["Umbraco:DocumentHub:Collections:0:Source"] = "memory",
            ["Umbraco:DocumentHub:Collections:0:Settings:Path"] = "/release-notes",
            ["Umbraco:DocumentHub:Collections:0:FileExtensions:0"] = ".md",
            ["Umbraco:DocumentHub:Collections:0:SortBy"] = "Modified",
            ["Umbraco:DocumentHub:Collections:0:SortDirection"] = "Descending",
            ["Umbraco:DocumentHub:Collections:1:Alias"] = "userGuides",
            ["Umbraco:DocumentHub:Collections:1:Name"] = "User guides",
            ["Umbraco:DocumentHub:Collections:1:Source"] = "memory",
            ["Umbraco:DocumentHub:Collections:1:FileExtensions:0"] = ".md",
            ["Umbraco:DocumentHub:Collections:1:FileExtensions:1"] = ".pdf",
        };

        foreach ((string key, string? value) in overrides ?? [])
        {
            values[key] = value;
        }

        var source = new RecordingDocumentSource("memory");
        var services = new ServiceCollection();
        services.AddDocumentHub(new ConfigurationBuilder().AddInMemoryCollection(values).Build());
        services.AddSingleton<IDocumentSource>(source);

        return (services.BuildServiceProvider().GetRequiredService<IDocumentHubService>(), source);
    }
}
