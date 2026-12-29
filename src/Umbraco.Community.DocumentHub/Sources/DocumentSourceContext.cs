using Microsoft.Extensions.Configuration;
using Umbraco.Community.DocumentHub.Configuration;

namespace Umbraco.Community.DocumentHub.Sources;

/// <summary>
/// The collection a source is asked to work on: its alias, source-specific settings and allowed file extensions.
/// </summary>
public sealed class DocumentSourceContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentSourceContext"/> class.
    /// </summary>
    /// <param name="collectionAlias">The alias of the collection.</param>
    /// <param name="settings">The source-specific settings of the collection.</param>
    /// <param name="fileExtensions">The allowed file extensions, such as <c>.md</c>.</param>
    public DocumentSourceContext(
        string collectionAlias,
        IReadOnlyDictionary<string, string?> settings,
        IEnumerable<string> fileExtensions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(collectionAlias);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(fileExtensions);

        CollectionAlias = collectionAlias;
        Settings = new Dictionary<string, string?>(settings, StringComparer.OrdinalIgnoreCase);
        FileExtensions = new HashSet<string>(fileExtensions.Select(NormalizeExtension), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The alias of the collection.
    /// </summary>
    public string CollectionAlias { get; }

    /// <summary>
    /// The source-specific settings of the collection. Keys are case-insensitive.
    /// </summary>
    public IReadOnlyDictionary<string, string?> Settings { get; }

    /// <summary>
    /// The allowed file extensions, normalized to start with a dot. Comparison is case-insensitive.
    /// </summary>
    public IReadOnlySet<string> FileExtensions { get; }

    /// <summary>
    /// The field the collection is sorted on by default. A source can use it to skip metadata that is expensive to read.
    /// </summary>
    public DocumentSortField SortBy { get; init; } = DocumentSortField.Name;

    /// <summary>
    /// Creates a context from configured collection options.
    /// </summary>
    /// <param name="collection">The collection options.</param>
    /// <returns>The context for the collection.</returns>
    public static DocumentSourceContext From(DocumentCollectionOptions collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        return new DocumentSourceContext(collection.Alias, collection.Settings, collection.FileExtensions) { SortBy = collection.SortBy };
    }

    /// <summary>
    /// Determines whether a file name has one of the allowed file extensions.
    /// </summary>
    /// <param name="fileName">The file name.</param>
    /// <returns><c>true</c> when the extension is allowed; otherwise <c>false</c>.</returns>
    public bool IsAllowedFileExtension(string fileName)
    {
        string extension = Path.GetExtension(fileName);
        return extension.Length > 0 && FileExtensions.Contains(extension);
    }

    /// <summary>
    /// Binds the settings to a strongly typed settings class.
    /// </summary>
    /// <typeparam name="TSettings">The settings class of the source.</typeparam>
    /// <returns>The bound settings.</returns>
    public TSettings GetSettings<TSettings>()
        where TSettings : class, new()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(Settings)
            .Build();

        TSettings settings = new();
        configuration.Bind(settings);
        return settings;
    }

    private static string NormalizeExtension(string extension)
    {
        string trimmed = extension.Trim();
        return trimmed.StartsWith('.') ? trimmed : "." + trimmed;
    }
}
