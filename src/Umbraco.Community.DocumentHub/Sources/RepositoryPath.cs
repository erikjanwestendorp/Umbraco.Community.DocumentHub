namespace Umbraco.Community.DocumentHub.Sources;

/// <summary>Validates directories and document IDs of sources that read from a Git repository.</summary>
internal static class RepositoryPath
{
    /// <summary>Whether an ID is a plain path relative to the configured directory, without hidden or traversing segments.</summary>
    public static bool IsValidDocumentId(string? documentId, bool includeSubdirectories)
    {
        if (string.IsNullOrWhiteSpace(documentId) || documentId.Contains('\\') || documentId.Any(char.IsControl))
        {
            return false;
        }

        string[] segments = documentId.Split('/');
        return (includeSubdirectories || segments.Length == 1)
            && segments.All(segment => segment.Length > 0 && !segment.StartsWith('.') && segment == segment.Trim());
    }

    /// <summary>Normalizes the configured directory to <c>/</c> or <c>/a/b</c>; <c>null</c> when it is unsafe.</summary>
    public static string? NormalizeRoot(string? path)
    {
        string trimmed = (path ?? string.Empty).Trim().Trim('/');
        if (trimmed.Length == 0)
        {
            return "/";
        }

        return IsValidDocumentId(trimmed, includeSubdirectories: true) ? "/" + trimmed : null;
    }
}
