using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Services;

/// <summary>
/// Caches the unfiltered document list of each collection for a short time.
/// </summary>
/// <remarks>
/// <para>
/// Entries are keyed by collection alias and a hash of the collection's source configuration (source alias, settings,
/// file extensions and default sort field), so a configuration change never serves a list read with the old configuration, and settings
/// such as tokens are never kept in a key.
/// </para>
/// <para>
/// Every user with DocumentHub access gets the same list: sources are not given the user, so there is no per-user
/// authorization scope to isolate. Concurrent requests for the same entry share one load. Failed or cancelled loads
/// are not cached.
/// </para>
/// </remarks>
internal sealed class DocumentListCache
{
    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;

    public DocumentListCache(TimeProvider timeProvider) => _timeProvider = timeProvider;

    public async Task<IReadOnlyList<DocumentMetadata>> GetOrLoadAsync(
        DocumentCollectionOptions collection,
        TimeSpan duration,
        Func<CancellationToken, Task<IReadOnlyList<DocumentMetadata>>> load,
        CancellationToken cancellationToken)
    {
        if (duration <= TimeSpan.Zero)
        {
            return await load(cancellationToken).ConfigureAwait(false);
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        RemoveExpired(now);

        string key = GetKey(collection);
        Entry entry = _entries.AddOrUpdate(
            key,
            _ => new Entry(load, now + duration),
            (_, existing) => existing.Expires > now ? existing : new Entry(load, now + duration));

        try
        {
            // The shared load is not cancelled with this request: other requests may be waiting for it.
            return await entry.Value.Value.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch when (entry.Value.Value.IsFaulted || entry.Value.Value.IsCanceled)
        {
            _entries.TryRemove(new KeyValuePair<string, Entry>(key, entry));
            throw;
        }
    }

    internal static string GetKey(DocumentCollectionOptions collection)
    {
        var fingerprint = new StringBuilder()
            .Append(collection.Source.ToLowerInvariant()).Append('\n')
            .Append(collection.SortBy).Append('\n');

        foreach ((string name, string? value) in collection.Settings.OrderBy(setting => setting.Key, StringComparer.OrdinalIgnoreCase))
        {
            fingerprint.Append(name.ToLowerInvariant()).Append('=').Append(value).Append('\n');
        }

        foreach (string extension in collection.FileExtensions.Select(extension => extension.ToLowerInvariant()).Order(StringComparer.Ordinal))
        {
            fingerprint.Append(extension).Append('\n');
        }

        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint.ToString())));
        return collection.Alias.ToLowerInvariant() + ":" + hash;
    }

    private void RemoveExpired(DateTimeOffset now)
    {
        foreach (KeyValuePair<string, Entry> pair in _entries)
        {
            if (pair.Value.Expires <= now)
            {
                _entries.TryRemove(pair);
            }
        }
    }

    private sealed class Entry
    {
        public Entry(Func<CancellationToken, Task<IReadOnlyList<DocumentMetadata>>> load, DateTimeOffset expires)
        {
            Value = new Lazy<Task<IReadOnlyList<DocumentMetadata>>>(() => LoadAsync(load), LazyThreadSafetyMode.ExecutionAndPublication);
            Expires = expires;
        }

        // Async, so a source that throws synchronously gives a faulted task instead of an exception the Lazy would keep.
        private static async Task<IReadOnlyList<DocumentMetadata>> LoadAsync(Func<CancellationToken, Task<IReadOnlyList<DocumentMetadata>>> load)
            => await load(CancellationToken.None).ConfigureAwait(false);

        public Lazy<Task<IReadOnlyList<DocumentMetadata>>> Value { get; }

        public DateTimeOffset Expires { get; }
    }
}
