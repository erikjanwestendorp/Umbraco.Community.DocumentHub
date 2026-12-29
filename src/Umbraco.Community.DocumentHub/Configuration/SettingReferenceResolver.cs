using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Umbraco.Community.DocumentHub.Configuration;

/// <summary>
/// Replaces collection settings that refer to another configuration key, such as <c>$DocumentHub:Secrets:Token</c>, with
/// the value of that key. A value that really starts with <c>$</c> is written as <c>$$</c>.
/// </summary>
/// <remarks>
/// Runs after the options are bound, so every source gets resolved settings and the cache sees a changed secret.
/// References that cannot be resolved are reported by <see cref="DocumentHubOptionsValidator"/>.
/// </remarks>
internal sealed class SettingReferenceResolver : IPostConfigureOptions<DocumentHubOptions>
{
    private const char Prefix = '$';

    private readonly IConfiguration _configuration;

    public SettingReferenceResolver(IConfiguration configuration) => _configuration = configuration;

    public void PostConfigure(string? name, DocumentHubOptions options)
    {
        foreach (DocumentCollectionOptions collection in options.Collections)
        {
            foreach ((string setting, string? value) in collection.Settings.ToList())
            {
                if (value is null || !value.StartsWith(Prefix))
                {
                    continue;
                }

                string key = value[1..];
                if (key.StartsWith(Prefix))
                {
                    collection.Settings[setting] = key;
                    continue;
                }

                // The resolved value is used as it is: it can start with '$' without being a reference itself.
                string? resolved = string.IsNullOrWhiteSpace(key) ? null : _configuration[key];
                if (string.IsNullOrWhiteSpace(resolved))
                {
                    collection.UnresolvedReferences[setting] = key;
                }
                else
                {
                    collection.Settings[setting] = resolved;
                }
            }
        }
    }
}
