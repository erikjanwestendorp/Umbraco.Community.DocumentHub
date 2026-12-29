namespace Umbraco.Community.DocumentHub.Sources.GitHub;

/// <summary>
/// The <c>Settings</c> of a collection that uses the <see cref="GitHubDocumentSource"/>.
/// </summary>
public sealed class GitHubDocumentSourceSettings
{
    /// <summary>The user or organization that owns the repository. Required.</summary>
    public string? Owner { get; set; }

    /// <summary>The repository name. Required.</summary>
    public string? Repository { get; set; }

    /// <summary>The branch to read; empty uses the repository's default branch.</summary>
    public string? Branch { get; set; }

    /// <summary>The directory in the repository, such as <c>/docs/release-notes</c>. Defaults to the repository root.</summary>
    public string? Path { get; set; }

    /// <summary>Whether documents in subdirectories of <see cref="Path"/> are included.</summary>
    public bool IncludeSubdirectories { get; set; }

    /// <summary>
    /// A token with read access to the contents of the repository. Optional for public repositories. Never put it in
    /// <c>appsettings.json</c>: use user secrets, environment variables or Azure Key Vault.
    /// </summary>
    public string? PersonalAccessToken { get; set; }

    /// <summary>
    /// The API URL, for GitHub Enterprise Server, such as <c>https://github.example.com/api/v3</c>. Defaults to
    /// <c>https://api.github.com</c>. Must use HTTPS.
    /// </summary>
    public string? BaseUrl { get; set; }
}
