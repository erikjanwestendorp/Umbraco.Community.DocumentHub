using System.Diagnostics.CodeAnalysis;

namespace Umbraco.Community.DocumentHub.Sources;

/// <summary>
/// Resolves the <see cref="IDocumentSource"/> implementations registered in dependency injection by alias.
/// </summary>
internal sealed class DocumentSourceRegistry : IDocumentSourceRegistry
{
    private readonly Dictionary<string, IDocumentSource> _sources;

    public DocumentSourceRegistry(IEnumerable<IDocumentSource> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);

        _sources = new Dictionary<string, IDocumentSource>(StringComparer.OrdinalIgnoreCase);
        foreach (IDocumentSource source in sources)
        {
            if (string.IsNullOrWhiteSpace(source.Alias))
            {
                throw new InvalidOperationException($"The document source {source.GetType().FullName} has no alias.");
            }

            if (!_sources.TryAdd(source.Alias, source))
            {
                throw new InvalidOperationException(
                    $"The document source alias '{source.Alias}' is registered by both {_sources[source.Alias].GetType().FullName} and {source.GetType().FullName}.");
            }
        }
    }

    public IReadOnlyCollection<string> Aliases => _sources.Keys;

    public bool TryGetSource(string alias, [NotNullWhen(true)] out IDocumentSource? source)
    {
        if (string.IsNullOrWhiteSpace(alias))
        {
            source = null;
            return false;
        }

        return _sources.TryGetValue(alias, out source);
    }
}
