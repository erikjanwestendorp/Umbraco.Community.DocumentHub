namespace Umbraco.Community.DocumentHub.Sources.AzureDevOps;

/// <summary>
/// The <c>Settings</c> of a collection that uses the <see cref="AzureDevOpsDocumentSource"/>.
/// </summary>
public sealed class AzureDevOpsDocumentSourceSettings
{
    /// <summary>The Azure DevOps organization (collection on Azure DevOps Server). Required.</summary>
    public string? Organization { get; set; }

    /// <summary>The project. Required.</summary>
    public string? Project { get; set; }

    /// <summary>The Git repository, by name or ID. Required.</summary>
    public string? Repository { get; set; }

    /// <summary>The branch to read; empty uses the repository's default branch.</summary>
    public string? Branch { get; set; }

    /// <summary>The directory in the repository, such as <c>/docs/release-notes</c>. Defaults to the repository root.</summary>
    public string? Path { get; set; }

    /// <summary>Whether documents in subdirectories of <see cref="Path"/> are included.</summary>
    public bool IncludeSubdirectories { get; set; }

    /// <summary>
    /// A personal access token with the Code (Read) scope. Leave empty for public projects. Never put it in
    /// <c>appsettings.json</c>: use user secrets, environment variables or Azure Key Vault.
    /// </summary>
    public string? PersonalAccessToken { get; set; }

    /// <summary>The service URL, for Azure DevOps Server. Defaults to <c>https://dev.azure.com</c>. Must use HTTPS.</summary>
    public string? BaseUrl { get; set; }
}
