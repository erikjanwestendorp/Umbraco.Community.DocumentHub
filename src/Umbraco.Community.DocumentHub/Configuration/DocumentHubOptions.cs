namespace Umbraco.Community.DocumentHub.Configuration;

/// <summary>
/// DocumentHub settings, bound from the <c>Umbraco:DocumentHub</c> configuration section.
/// </summary>
public sealed class DocumentHubOptions
{
    /// <summary>
    /// The title of the header app and the DocumentHub modal.
    /// </summary>
    public string Title { get; set; } = "Documentation";

    /// <summary>
    /// The icon of the header app, for example <c>icon-book-alt</c>.
    /// </summary>
    public string Icon { get; set; } = "icon-book-alt";

    /// <summary>
    /// The document collections, in display order.
    /// </summary>
    public List<DocumentCollectionOptions> Collections { get; set; } = [];
}
