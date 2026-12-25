using Umbraco.Community.DocumentHub.Configuration;

namespace Umbraco.Community.DocumentHub.Services;

/// <summary>
/// Narrows and orders the documents of a collection. Unset values fall back to the collection's configuration.
/// </summary>
public sealed record DocumentListQuery
{
    /// <summary>The maximum length of <see cref="Filter"/>.</summary>
    public const int MaxFilterLength = 200;

    /// <summary>
    /// Text that the display name or file name must contain, ignoring case. Blank means no filter.
    /// </summary>
    public string? Filter { get; init; }

    /// <summary>The field to sort on; <c>null</c> uses the collection's default.</summary>
    public DocumentSortField? SortBy { get; init; }

    /// <summary>The sort direction; <c>null</c> uses the collection's default.</summary>
    public DocumentSortDirection? SortDirection { get; init; }
}
