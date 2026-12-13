using Umbraco.Community.DocumentHub.Configuration;

namespace Umbraco.Community.DocumentHub.Api.Models;

/// <summary>
/// The DocumentHub configuration as needed by the backoffice.
/// </summary>
public sealed class DocumentHubConfigurationResponseModel
{
    /// <summary>The title of the header app and modal.</summary>
    public required string Title { get; init; }

    /// <summary>The icon of the header app.</summary>
    public required string Icon { get; init; }

    /// <summary>The collections, in display order.</summary>
    public required IReadOnlyList<DocumentCollectionResponseModel> Collections { get; init; }
}

/// <summary>
/// A document collection. Source settings are not exposed.
/// </summary>
public sealed class DocumentCollectionResponseModel
{
    /// <summary>The alias of the collection.</summary>
    public required string Alias { get; init; }

    /// <summary>The name of the collection.</summary>
    public required string Name { get; init; }

    /// <summary>The default sort field.</summary>
    public required DocumentSortField SortBy { get; init; }

    /// <summary>The default sort direction.</summary>
    public required DocumentSortDirection SortDirection { get; init; }
}
