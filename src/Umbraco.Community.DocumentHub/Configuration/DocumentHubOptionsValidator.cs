using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Configuration;

/// <summary>
/// Validates <see cref="DocumentHubOptions"/>: required values, alias format, duplicate aliases, unknown sources, setting references and file extensions.
/// </summary>
internal sealed partial class DocumentHubOptionsValidator : IValidateOptions<DocumentHubOptions>
{
    private readonly IDocumentSourceRegistry _sourceRegistry;

    public DocumentHubOptionsValidator(IDocumentSourceRegistry sourceRegistry) => _sourceRegistry = sourceRegistry;

    public ValidateOptionsResult Validate(string? name, DocumentHubOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Title))
        {
            failures.Add($"{Constants.ConfigurationSection}:Title is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Icon))
        {
            failures.Add($"{Constants.ConfigurationSection}:Icon is required.");
        }

        if (options.CacheDuration < TimeSpan.Zero || options.CacheDuration > DocumentHubOptions.MaxCacheDuration)
        {
            failures.Add($"{Constants.ConfigurationSection}:CacheDuration must be between 00:00:00 (no caching) and 1.00:00:00.");
        }

        if (options.MaxFileSize <= 0)
        {
            failures.Add($"{Constants.ConfigurationSection}:MaxFileSize must be a positive number of bytes.");
        }

        var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < options.Collections.Count; index++)
        {
            DocumentCollectionOptions collection = options.Collections[index];
            string path = $"{Constants.ConfigurationSection}:Collections:{index}";

            if (string.IsNullOrWhiteSpace(collection.Alias))
            {
                failures.Add($"{path}:Alias is required.");
            }
            else if (!AliasPattern().IsMatch(collection.Alias))
            {
                failures.Add($"{path}:Alias '{collection.Alias}' is invalid. Use letters, digits, '-' or '_', starting with a letter.");
            }
            else if (!aliases.Add(collection.Alias))
            {
                failures.Add($"{path}:Alias '{collection.Alias}' is used by more than one collection. Collection aliases must be unique (case-insensitive).");
            }

            if (string.IsNullOrWhiteSpace(collection.Name))
            {
                failures.Add($"{path}:Name is required.");
            }

            if (string.IsNullOrWhiteSpace(collection.Source))
            {
                failures.Add($"{path}:Source is required.");
            }
            else if (!_sourceRegistry.TryGetSource(collection.Source, out _))
            {
                string known = _sourceRegistry.Aliases.Count == 0
                    ? "no sources are registered"
                    : "registered sources: " + string.Join(", ", _sourceRegistry.Aliases.Order(StringComparer.OrdinalIgnoreCase));
                failures.Add($"{path}:Source '{collection.Source}' is unknown ({known}).");
            }

            // Names the key only: neither the value of a setting nor that of the key is ever reported.
            foreach ((string setting, string key) in collection.UnresolvedReferences)
            {
                failures.Add(string.IsNullOrWhiteSpace(key)
                    ? $"{path}:Settings:{setting} is '$' without a configuration key. Use '$' followed by a key, or '$$' for a value that starts with '$'."
                    : $"{path}:Settings:{setting} refers to configuration key '{key}', which is missing or empty. Use '$$' for a value that starts with '$'.");
            }

            if (collection.MaxFileSize <= 0)
            {
                failures.Add($"{path}:MaxFileSize must be a positive number of bytes.");
            }

            if (collection.FileExtensions.Count == 0)
            {
                failures.Add($"{path}:FileExtensions requires at least one file extension, such as \".md\".");
            }

            foreach (string extension in collection.FileExtensions)
            {
                if (!FileExtensionPattern().IsMatch(extension ?? string.Empty))
                {
                    failures.Add($"{path}:FileExtensions value '{extension}' is invalid. Use a dot followed by letters or digits, such as \".md\".");
                }
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_-]*$")]
    private static partial Regex AliasPattern();

    [GeneratedRegex(@"^\.[A-Za-z0-9]+$")]
    private static partial Regex FileExtensionPattern();
}
