using System.Diagnostics.CodeAnalysis;

namespace Umbraco.Community.DocumentHub.Sources;

/// <summary>
/// Resolves registered document sources by alias.
/// </summary>
public interface IDocumentSourceRegistry
{
    /// <summary>
    /// The aliases of all registered sources.
    /// </summary>
    IReadOnlyCollection<string> Aliases { get; }

    /// <summary>
    /// Tries to find the source registered with an alias. Aliases are case-insensitive.
    /// </summary>
    /// <param name="alias">The source alias.</param>
    /// <param name="source">The source, when found.</param>
    /// <returns><c>true</c> when a source is registered with the alias; otherwise <c>false</c>.</returns>
    bool TryGetSource(string alias, [NotNullWhen(true)] out IDocumentSource? source);
}
