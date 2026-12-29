namespace Umbraco.Community.DocumentHub.Configuration;

/// <summary>
/// A configured document collection: a named group of documents read from one source.
/// </summary>
public sealed class DocumentCollectionOptions
{
    /// <summary>
    /// The unique alias of the collection, used in URLs. Letters, digits, hyphens and underscores; starts with a letter.
    /// </summary>
    public string Alias { get; set; } = string.Empty;

    /// <summary>
    /// The name shown to users.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The alias of the document source, for example <c>fileSystem</c>, <c>azureDevOps</c> or <c>gitHub</c>.
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Source-specific settings, such as a path or repository. Keys are case-insensitive.
    /// </summary>
    /// <remarks>
    /// Do not store credentials in appsettings.json: supply them through environment variables, user secrets or Azure Key Vault.
    /// </remarks>
    public Dictionary<string, string?> Settings { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The allowed file extensions, for example <c>.md</c> and <c>.pdf</c>. At least one is required.
    /// </summary>
    public List<string> FileExtensions { get; set; } = [];

    /// <summary>
    /// The field documents are sorted on by default.
    /// </summary>
    public DocumentSortField SortBy { get; set; } = DocumentSortField.Name;

    /// <summary>
    /// The default sort direction.
    /// </summary>
    public DocumentSortDirection SortDirection { get; set; } = DocumentSortDirection.Ascending;

    /// <summary>
    /// The largest document of this collection, in bytes, that may be served; <c>null</c> uses
    /// <see cref="DocumentHubOptions.MaxFileSize"/>.
    /// </summary>
    public long? MaxFileSize { get; set; }
}
