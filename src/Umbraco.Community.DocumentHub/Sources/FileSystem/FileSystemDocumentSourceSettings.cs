namespace Umbraco.Community.DocumentHub.Sources.FileSystem;

/// <summary>
/// Settings of a collection that uses the <c>fileSystem</c> source.
/// </summary>
public sealed class FileSystemDocumentSourceSettings
{
    /// <summary>
    /// The root directory of the collection. A relative path is resolved against the application's content root.
    /// </summary>
    public string? Path { get; set; }

    /// <summary>
    /// Whether documents in subdirectories of <see cref="Path"/> are included. Default: <c>false</c>.
    /// </summary>
    public bool IncludeSubdirectories { get; set; }
}
