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
    /// How long the document list of a collection is cached in memory. <see cref="TimeSpan.Zero"/> disables caching.
    /// At most one day.
    /// </summary>
    public TimeSpan CacheDuration { get; set; } = DefaultCacheDuration;

    /// <summary>
    /// The largest document, in bytes, that may be served. Collections can lower or raise it with their own value.
    /// </summary>
    public long MaxFileSize { get; set; } = DefaultMaxFileSize;

    /// <summary>The default of <see cref="CacheDuration"/>: five minutes.</summary>
    public static readonly TimeSpan DefaultCacheDuration = TimeSpan.FromMinutes(5);

    /// <summary>The longest allowed <see cref="CacheDuration"/>.</summary>
    public static readonly TimeSpan MaxCacheDuration = TimeSpan.FromDays(1);

    /// <summary>The default of <see cref="MaxFileSize"/>: 50 MB.</summary>
    public const long DefaultMaxFileSize = 50L * 1024 * 1024;

    /// <summary>
    /// The document collections, in display order.
    /// </summary>
    public List<DocumentCollectionOptions> Collections { get; set; } = [];
}
