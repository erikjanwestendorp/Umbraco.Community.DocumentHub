namespace Umbraco.Community.DocumentHub.Sources.Media;

/// <summary>
/// The <c>Settings</c> of a collection that uses the <see cref="MediaDocumentSource"/>.
/// </summary>
public sealed class MediaDocumentSourceSettings
{
    /// <summary>The key (GUID) of a media folder; empty starts at the root of the Media section.</summary>
    public string? Folder { get; set; }

    /// <summary>Whether documents in subfolders of <see cref="Folder"/> are included.</summary>
    public bool IncludeSubdirectories { get; set; }
}
