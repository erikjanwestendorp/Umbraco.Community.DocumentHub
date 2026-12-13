namespace Umbraco.Community.DocumentHub.Api.Models;

/// <summary>
/// The documents of a collection.
/// </summary>
public sealed class DocumentListResponseModel
{
    /// <summary>The number of documents.</summary>
    public required int Total { get; init; }

    /// <summary>The documents, in the collection's default sort order.</summary>
    public required IReadOnlyList<DocumentResponseModel> Items { get; init; }
}
