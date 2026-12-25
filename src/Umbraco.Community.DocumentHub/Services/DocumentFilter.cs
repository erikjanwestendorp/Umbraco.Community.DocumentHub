using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Services;

/// <summary>
/// Filters documents on text in their display name or file name, ignoring case.
/// </summary>
internal static class DocumentFilter
{
    public static IEnumerable<DocumentMetadata> Apply(IEnumerable<DocumentMetadata> documents, string? filter)
    {
        string? term = filter?.Trim();
        if (string.IsNullOrEmpty(term))
        {
            return documents;
        }

        return documents.Where(document =>
            document.DisplayName.Contains(term, StringComparison.InvariantCultureIgnoreCase)
            || document.FileName.Contains(term, StringComparison.InvariantCultureIgnoreCase));
    }
}
