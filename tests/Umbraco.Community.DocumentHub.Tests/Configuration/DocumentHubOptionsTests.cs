using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.DependencyInjection;
using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Configuration;

[TestFixture]
public class DocumentHubOptionsTests
{
    private static readonly Dictionary<string, string?> ExampleConfiguration = new()
    {
        ["Umbraco:DocumentHub:Title"] = "Docs",
        ["Umbraco:DocumentHub:Icon"] = "icon-book",
        ["Umbraco:DocumentHub:Collections:0:Alias"] = "releaseNotes",
        ["Umbraco:DocumentHub:Collections:0:Name"] = "Release notes",
        ["Umbraco:DocumentHub:Collections:0:Source"] = "azureDevOps",
        ["Umbraco:DocumentHub:Collections:0:Settings:Organization"] = "my-organization",
        ["Umbraco:DocumentHub:Collections:0:Settings:Path"] = "/docs/release-notes",
        ["Umbraco:DocumentHub:Collections:0:FileExtensions:0"] = ".md",
        ["Umbraco:DocumentHub:Collections:0:SortDirection"] = "Descending",
        ["Umbraco:DocumentHub:Collections:1:Alias"] = "userGuides",
        ["Umbraco:DocumentHub:Collections:1:Name"] = "User guides",
        ["Umbraco:DocumentHub:Collections:1:Source"] = "fileSystem",
        ["Umbraco:DocumentHub:Collections:1:Settings:Path"] = "Documentation/UserGuides",
        ["Umbraco:DocumentHub:Collections:1:FileExtensions:0"] = ".md",
        ["Umbraco:DocumentHub:Collections:1:FileExtensions:1"] = ".pdf",
    };

    [Test]
    public void Binds_ExampleConfiguration()
    {
        DocumentHubOptions options = BuildServices(ExampleConfiguration).GetRequiredService<IOptions<DocumentHubOptions>>().Value;

        Assert.Multiple(() =>
        {
            Assert.That(options.Title, Is.EqualTo("Docs"));
            Assert.That(options.Icon, Is.EqualTo("icon-book"));
            Assert.That(options.Collections, Has.Count.EqualTo(2));

            DocumentCollectionOptions releaseNotes = options.Collections[0];
            Assert.That(releaseNotes.Alias, Is.EqualTo("releaseNotes"));
            Assert.That(releaseNotes.Source, Is.EqualTo("azureDevOps"));
            Assert.That(releaseNotes.Settings["organization"], Is.EqualTo("my-organization"));
            Assert.That(releaseNotes.FileExtensions, Is.EqualTo(new[] { ".md" }));
            Assert.That(releaseNotes.SortBy, Is.EqualTo(DocumentSortField.Name));
            Assert.That(releaseNotes.SortDirection, Is.EqualTo(DocumentSortDirection.Descending));

            DocumentCollectionOptions userGuides = options.Collections[1];
            Assert.That(userGuides.FileExtensions, Is.EqualTo(new[] { ".md", ".pdf" }));
            Assert.That(userGuides.SortDirection, Is.EqualTo(DocumentSortDirection.Ascending));
        });
    }

    [Test]
    public void Defaults_WhenSectionIsMissing()
    {
        DocumentHubOptions options = BuildServices([]).GetRequiredService<IOptions<DocumentHubOptions>>().Value;

        Assert.Multiple(() =>
        {
            Assert.That(options.Title, Is.EqualTo("Documentation"));
            Assert.That(options.Icon, Is.EqualTo("icon-book-alt"));
            Assert.That(options.Collections, Is.Empty);
            Assert.That(options.CacheDuration, Is.EqualTo(TimeSpan.FromMinutes(5)));
            Assert.That(options.MaxFileSize, Is.EqualTo(50L * 1024 * 1024));
        });
    }

    [Test]
    public void AddDocumentHub_CalledTwice_DoesNotBindCollectionsTwice()
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(ExampleConfiguration).Build();
        var services = new ServiceCollection();
        services.AddDocumentHub(configuration).AddDocumentHub(configuration);
        services.AddDocumentSource<FileSystemFakeSource>().AddDocumentSource<AzureDevOpsFakeSource>().AddDocumentSource<FileSystemFakeSource>();
        ServiceProvider provider = services.BuildServiceProvider();

        Assert.Multiple(() =>
        {
            Assert.That(provider.GetRequiredService<IOptions<DocumentHubOptions>>().Value.Collections, Has.Count.EqualTo(2));
            Assert.That(provider.GetServices<IDocumentSource>().Count(), Is.EqualTo(2));
        });
    }

    [Test]
    public void Validation_Throws_WithClearMessages_ForInvalidConfiguration()
    {
        var configuration = new Dictionary<string, string?>
        {
            ["Umbraco:DocumentHub:Title"] = " ",
            ["Umbraco:DocumentHub:Collections:0:Alias"] = "docs",
            ["Umbraco:DocumentHub:Collections:0:Name"] = "Docs",
            ["Umbraco:DocumentHub:Collections:0:Source"] = "sharePoint",
            ["Umbraco:DocumentHub:Collections:0:FileExtensions:0"] = ".md",
            ["Umbraco:DocumentHub:Collections:1:Alias"] = "DOCS",
            ["Umbraco:DocumentHub:Collections:1:Name"] = "Docs again",
            ["Umbraco:DocumentHub:Collections:1:Source"] = "fileSystem",
            ["Umbraco:DocumentHub:Collections:1:FileExtensions:0"] = "*.pdf",
        };

        var exception = Assert.Throws<OptionsValidationException>(
            () => _ = BuildServices(configuration).GetRequiredService<IOptions<DocumentHubOptions>>().Value);

        Assert.That(exception!.Failures, Is.EquivalentTo(new[]
        {
            "Umbraco:DocumentHub:Title is required.",
            "Umbraco:DocumentHub:Collections:0:Source 'sharePoint' is unknown (registered sources: azureDevOps, fileSystem).",
            "Umbraco:DocumentHub:Collections:1:Alias 'DOCS' is used by more than one collection. Collection aliases must be unique (case-insensitive).",
            "Umbraco:DocumentHub:Collections:1:FileExtensions value '*.pdf' is invalid. Use a dot followed by letters or digits, such as \".md\".",
        }));
    }

    [Test]
    public void Validation_ReportsMissingValues()
    {
        var options = new DocumentHubOptions { Collections = [new DocumentCollectionOptions { Alias = "1st" }] };
        var validator = new DocumentHubOptionsValidator(new DocumentSourceRegistry([]));

        ValidateOptionsResult result = validator.Validate(null, options);

        Assert.That(result.Failures, Is.EquivalentTo(new[]
        {
            "Umbraco:DocumentHub:Collections:0:Alias '1st' is invalid. Use letters, digits, '-' or '_', starting with a letter.",
            "Umbraco:DocumentHub:Collections:0:Name is required.",
            "Umbraco:DocumentHub:Collections:0:Source is required.",
            "Umbraco:DocumentHub:Collections:0:FileExtensions requires at least one file extension, such as \".md\".",
        }));
    }

    [TestCase("-00:00:01")]
    [TestCase("1.00:00:01")]
    public void Validation_RejectsCacheDurationOutOfRange(string duration)
    {
        var options = new DocumentHubOptions { CacheDuration = TimeSpan.Parse(duration, System.Globalization.CultureInfo.InvariantCulture) };

        ValidateOptionsResult result = new DocumentHubOptionsValidator(new DocumentSourceRegistry([])).Validate(null, options);

        Assert.That(result.Failures, Is.EqualTo(new[] { "Umbraco:DocumentHub:CacheDuration must be between 00:00:00 (no caching) and 1.00:00:00." }));
    }

    [Test]
    public void Validation_RejectsNonPositiveMaxFileSizes()
    {
        var options = new DocumentHubOptions
        {
            MaxFileSize = 0,
            Collections = [new DocumentCollectionOptions { Alias = "docs", Name = "Docs", Source = "fileSystem", FileExtensions = [".md"], MaxFileSize = -1 }],
        };

        ValidateOptionsResult result = new DocumentHubOptionsValidator(new DocumentSourceRegistry([new FileSystemFakeSource()])).Validate(null, options);

        Assert.That(result.Failures, Is.EquivalentTo(new[]
        {
            "Umbraco:DocumentHub:MaxFileSize must be a positive number of bytes.",
            "Umbraco:DocumentHub:Collections:0:MaxFileSize must be a positive number of bytes.",
        }));
    }

    [Test]
    public void Validation_NeverReportsSettingValues()
    {
        var options = new DocumentHubOptions
        {
            Collections =
            [
                new DocumentCollectionOptions
                {
                    Alias = "docs",
                    Source = "unknown",
                    Settings = new(StringComparer.OrdinalIgnoreCase) { ["Token"] = "secret-token" },
                },
            ],
        };

        ValidateOptionsResult result = new DocumentHubOptionsValidator(new DocumentSourceRegistry([])).Validate(null, options);

        Assert.That(result.Failures, Has.None.Contain("secret-token"));
    }

    [Test]
    public void Validation_Succeeds_ForExampleConfiguration()
    {
        Assert.DoesNotThrow(() => _ = BuildServices(ExampleConfiguration).GetRequiredService<IOptions<DocumentHubOptions>>().Value);
    }

    [Test]
    public void SettingReference_IsReplacedByTheValueOfTheKey_InEverySource()
    {
        DocumentHubOptions options = BuildServices(new(ExampleConfiguration)
        {
            ["Umbraco:DocumentHub:Collections:0:Settings:PersonalAccessToken"] = "$DocumentHub:Secrets:Token",
            ["Umbraco:DocumentHub:Collections:1:Settings:Path"] = "$documenthub:guides",
            ["DocumentHub:Secrets:Token"] = "$secret-token",
            ["DocumentHub:Guides"] = "Documentation",
        }).GetRequiredService<IOptions<DocumentHubOptions>>().Value;

        Assert.Multiple(() =>
        {
            Assert.That(options.Collections[0].Settings["PersonalAccessToken"], Is.EqualTo("$secret-token"), "a resolved value is not a reference");
            Assert.That(options.Collections[1].Settings["Path"], Is.EqualTo("Documentation"));
        });
    }

    [TestCase("$$docs", "$docs")]
    [TestCase("$$$docs", "$$docs")]
    [TestCase("$$", "$")]
    [TestCase("/docs", "/docs")]
    [TestCase("/docs/$new", "/docs/$new")]
    [TestCase("", "")]
    public void SettingValue_ThatIsNoReference_IsKept_AndEscapesAreRemoved(string value, string expected)
    {
        DocumentHubOptions options = BuildServices(new(ExampleConfiguration) { ["Umbraco:DocumentHub:Collections:0:Settings:Path"] = value })
            .GetRequiredService<IOptions<DocumentHubOptions>>().Value;

        Assert.That(options.Collections[0].Settings["Path"], Is.EqualTo(expected));
    }

    [TestCase(null)]
    [TestCase(" ")]
    public void SettingReference_ToMissingOrEmptyKey_IsReported(string? value)
    {
        ServiceProvider services = BuildServices(new(ExampleConfiguration)
        {
            ["Umbraco:DocumentHub:Collections:0:Settings:PersonalAccessToken"] = "$DocumentHub:Secrets:Token",
            ["Umbraco:DocumentHub:Collections:1:Settings:Path"] = "$",
            ["DocumentHub:Secrets:Token"] = value,
        });

        var exception = Assert.Throws<OptionsValidationException>(() => _ = services.GetRequiredService<IOptions<DocumentHubOptions>>().Value);

        Assert.That(exception!.Failures, Is.EquivalentTo(new[]
        {
            "Umbraco:DocumentHub:Collections:0:Settings:PersonalAccessToken refers to configuration key 'DocumentHub:Secrets:Token', which is missing or empty. Use '$$' for a value that starts with '$'.",
            "Umbraco:DocumentHub:Collections:1:Settings:Path is '$' without a configuration key. Use '$' followed by a key, or '$$' for a value that starts with '$'.",
        }));
    }

    [Test]
    public void RotatedSecret_IsUsedAfterReload_AndChangesTheCacheKey_WithoutBeingInIt()
    {
        IConfigurationRoot configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>(ExampleConfiguration)
        {
            ["Umbraco:DocumentHub:Collections:0:Settings:PersonalAccessToken"] = "$DocumentHub:Secrets:Token",
            ["DocumentHub:Secrets:Token"] = "first-token",
        }).Build();
        var services = new ServiceCollection();
        services.AddDocumentHub(configuration);
        services.AddDocumentSource<FileSystemFakeSource>().AddDocumentSource<AzureDevOpsFakeSource>();
        var monitor = services.BuildServiceProvider().GetRequiredService<IOptionsMonitor<DocumentHubOptions>>();
        string before = DocumentListCache.GetKey(monitor.CurrentValue.Collections[0]);

        configuration["DocumentHub:Secrets:Token"] = "second-token";
        configuration.Reload();

        DocumentCollectionOptions collection = monitor.CurrentValue.Collections[0];
        string after = DocumentListCache.GetKey(collection);
        Assert.Multiple(() =>
        {
            Assert.That(collection.Settings["PersonalAccessToken"], Is.EqualTo("second-token"));
            Assert.That(after, Is.Not.EqualTo(before));
            Assert.That(before + after, Does.Not.Contain("-token"));
        });
    }

    private static ServiceProvider BuildServices(Dictionary<string, string?> values)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddDocumentHub(configuration);
        services.AddDocumentSource<FileSystemFakeSource>();
        services.AddDocumentSource<AzureDevOpsFakeSource>();
        return services.BuildServiceProvider();
    }
}
