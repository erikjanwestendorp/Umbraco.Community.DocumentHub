using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Services;

/// <summary>
/// Sorts documents deterministically. Documents without a value for the sort field come last in both directions;
/// ties are broken by display name and then by ID.
/// </summary>
internal static class DocumentSorter
{
    private static readonly StringComparer NameComparer = StringComparer.InvariantCultureIgnoreCase;

    public static IReadOnlyList<DocumentMetadata> Sort(
        IEnumerable<DocumentMetadata> documents,
        DocumentSortField sortBy,
        DocumentSortDirection direction)
    {
        bool descending = direction == DocumentSortDirection.Descending;

        IOrderedEnumerable<DocumentMetadata> ordered = sortBy switch
        {
            DocumentSortField.Modified => documents
                .OrderBy(document => document.Modified is null)
                .ThenBy(document => document.Modified, descending),
            DocumentSortField.Size => documents
                .OrderBy(document => document.Size is null)
                .ThenBy(document => document.Size, descending),
            DocumentSortField.FileName => documents.OrderBy(document => document.FileName, NameComparer, descending),
            _ => documents.OrderBy(document => document.DisplayName, NameComparer, descending),
        };

        return ordered
            .ThenBy(document => document.DisplayName, NameComparer)
            .ThenBy(document => document.Id, StringComparer.Ordinal)
            .ToList();
    }

    private static IOrderedEnumerable<T> ThenBy<T, TKey>(this IOrderedEnumerable<T> source, Func<T, TKey> keySelector, bool descending)
        => descending ? source.ThenByDescending(keySelector) : source.ThenBy(keySelector);

    private static IOrderedEnumerable<T> OrderBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> keySelector, IComparer<TKey> comparer, bool descending)
        => descending ? source.OrderByDescending(keySelector, comparer) : source.OrderBy(keySelector, comparer);
}
