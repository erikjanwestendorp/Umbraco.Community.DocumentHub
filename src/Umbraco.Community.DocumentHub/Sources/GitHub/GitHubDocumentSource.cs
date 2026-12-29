using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Umbraco.Community.DocumentHub.Configuration;

namespace Umbraco.Community.DocumentHub.Sources.GitHub;

/// <summary>
/// Serves documents from a directory in a GitHub repository, read at request time through the GitHub REST API.
/// </summary>
/// <remarks>
/// <para>
/// Document IDs are paths relative to the configured directory, using <c>/</c> as separator. Requested IDs are treated
/// as untrusted: only documents found in the listing of the directory are requested, by their blob SHA. The token is
/// only sent to the configured HTTPS service and never logged or returned.
/// </para>
/// <para>
/// GitHub limits the number of requests per hour. The last listing of each collection is therefore kept: it is
/// revalidated with its ETag, serves as fallback when the limit is reached, and holds the commit dates that were read.
/// </para>
/// </remarks>
public sealed class GitHubDocumentSource : IDocumentSource
{
    /// <summary>The alias of this source.</summary>
    public const string SourceAlias = "gitHub";

    /// <summary>The name of the <see cref="HttpClient"/> used by this source.</summary>
    public const string HttpClientName = "Umbraco.Community.DocumentHub.GitHub";

    private const string ApiVersion = "2022-11-28";
    private const string DefaultBaseUrl = "https://api.github.com";
    private const string JsonMediaType = "application/vnd.github+json";
    private const string RawMediaType = "application/vnd.github.raw+json";
    private const string SymbolicLinkMode = "120000";
    private const int MaxConcurrentDateRequests = 4;

    /// <summary>How long opening documents uses the last listing without revalidating it.</summary>
    internal static readonly TimeSpan ListingLifetime = TimeSpan.FromMinutes(5);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GitHubDocumentSource> _logger;

    // The last listing by collection alias. A listing is only used for the settings (and token) it was read with.
    private readonly ConcurrentDictionary<string, Listing> _listings = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="GitHubDocumentSource"/> class.
    /// </summary>
    /// <param name="httpClientFactory">Creates the HTTP client named <see cref="HttpClientName"/>.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="logger">The logger.</param>
    public GitHubDocumentSource(IHttpClientFactory httpClientFactory, TimeProvider timeProvider, ILogger<GitHubDocumentSource> logger)
    {
        _httpClientFactory = httpClientFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Alias => SourceAlias;

    /// <inheritdoc />
    public async Task<IReadOnlyList<DocumentMetadata>> GetDocumentsAsync(DocumentSourceContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        Repository repository = Repository.From(context);

        (Listing listing, bool rateLimited) = await ReadListingAsync(repository, context, cancellationToken);

        // Every date costs a request, so they are only read when the collection is sorted on them.
        if (context.SortBy == DocumentSortField.Modified && !rateLimited)
        {
            await ReadDatesAsync(repository, listing, context, cancellationToken);
        }

        return listing.Files.Select(file => CreateMetadata(repository, listing, file.Key, file.Value)).ToList();
    }

    /// <inheritdoc />
    public async Task<DocumentContent?> GetContentAsync(DocumentSourceContext context, string documentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        Repository repository = Repository.From(context);

        if (!RepositoryPath.IsValidDocumentId(documentId, repository.IncludeSubdirectories) || !context.IsAllowedFileExtension(documentId))
        {
            return null;
        }

        // Use the listing the user picked the document from, so list and content come from the same commit.
        Listing? listing = GetLastListing(repository, context);
        if (listing is null || _timeProvider.GetUtcNow() - listing.Validated >= ListingLifetime)
        {
            (listing, _) = await ReadListingAsync(repository, context, cancellationToken);
        }

        if (!listing.Files.TryGetValue(documentId, out GitFile? file))
        {
            return null;
        }

        HttpResponseMessage response = await SendAsync(
            repository,
            repository.ApiUrl("git/blobs/" + Uri.EscapeDataString(file.Sha)),
            cancellationToken,
            accept: RawMediaType,
            completion: HttpCompletionOption.ResponseHeadersRead);
        try
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                response.Dispose();
                return null;
            }

            EnsureSuccess(response, repository, context);
            Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return new DocumentContent(CreateMetadata(repository, listing, documentId, file), new HttpResponseStream(stream, response));
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private Listing? GetLastListing(Repository repository, DocumentSourceContext context)
        => _listings.TryGetValue(context.CollectionAlias, out Listing? listing) && listing.Fingerprint == repository.Fingerprint ? listing : null;

    /// <summary>
    /// Reads the documents of the collection, or revalidates the last listing. When the rate limit is reached, the last
    /// listing is returned as it is.
    /// </summary>
    private async Task<(Listing Listing, bool RateLimited)> ReadListingAsync(
        Repository repository,
        DocumentSourceContext context,
        CancellationToken cancellationToken)
    {
        Listing? last = GetLastListing(repository, context);

        using HttpResponseMessage response = await SendAsync(
            repository,
            repository.ApiUrl($"git/trees/{Uri.EscapeDataString(repository.Reference)}?recursive=1"),
            cancellationToken,
            etag: last?.ETag);

        if (last is not null && response.StatusCode == HttpStatusCode.NotModified)
        {
            return (Store(last with { Validated = _timeProvider.GetUtcNow() }), false);
        }

        if (last is not null && IsRateLimited(response))
        {
            _logger.LogWarning(
                "The GitHub rate limit is reached for collection '{Collection}'; the documents listed before are used. {Reset}",
                context.CollectionAlias,
                DescribeReset(response));
            return (last, true);
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new DocumentSourceException(
                $"GitHub could not find {repository.Description}, or the token has no access to it (HTTP 404), for collection '{context.CollectionAlias}'. "
                + "Check the owner, repository and branch; a private repository needs a token with read access to its contents.");
        }

        EnsureSuccess(response, repository, context);
        Tree tree = await ReadJsonAsync<Tree>(response, repository, context, cancellationToken);
        List<TreeEntry> entries = tree.Entries ?? [];

        if (tree.Truncated)
        {
            _logger.LogWarning(
                "GitHub returned an incomplete file list for {Repository}, because the repository is too large. Documents can be missing from collection '{Collection}'.",
                repository.Description,
                context.CollectionAlias);
        }
        else if (repository.Root != "/" && !entries.Any(entry => entry.Type == "tree" && "/" + entry.Path == repository.Root))
        {
            throw new DocumentSourceException(
                $"GitHub could not find the directory '{repository.Root}' in {repository.Description} for collection '{context.CollectionAlias}'. Directory names are case-sensitive.");
        }

        var files = new Dictionary<string, GitFile>(StringComparer.Ordinal);
        foreach (TreeEntry entry in entries)
        {
            // The blob of a symbolic link is the path it points to, not a document.
            if (entry.Type == "blob"
                && entry.Mode != SymbolicLinkMode
                && !string.IsNullOrEmpty(entry.Sha)
                && repository.ToDocumentId(entry.Path) is { } documentId
                && context.IsAllowedFileExtension(documentId))
            {
                files[documentId] = new GitFile(entry.Sha, entry.Size);
            }
        }

        // A date stays valid for as long as the file has the same content.
        var dates = new ConcurrentDictionary<string, DateTimeOffset?>(StringComparer.Ordinal);
        foreach ((string documentId, DateTimeOffset? date) in last?.Dates ?? [])
        {
            if (files.TryGetValue(documentId, out GitFile? file) && last!.Files[documentId].Sha == file.Sha)
            {
                dates[documentId] = date;
            }
        }

        return (Store(new Listing(repository.Fingerprint, response.Headers.ETag, _timeProvider.GetUtcNow(), files, dates)), false);

        Listing Store(Listing listing) => _listings[context.CollectionAlias] = listing;
    }

    /// <summary>
    /// Reads the date of the last commit of every document that has none yet. The dates are optional: when GitHub refuses
    /// one, the remaining documents stay without a date until the list is read again.
    /// </summary>
    private async Task ReadDatesAsync(Repository repository, Listing listing, DocumentSourceContext context, CancellationToken cancellationToken)
    {
        string? failure = null;
        await Parallel.ForEachAsync(
            listing.Files.Keys.Where(documentId => !listing.Dates.ContainsKey(documentId)),
            new ParallelOptions { MaxDegreeOfParallelism = MaxConcurrentDateRequests, CancellationToken = cancellationToken },
            async (documentId, token) =>
            {
                if (Volatile.Read(ref failure) is not null)
                {
                    return;
                }

                string query = "path=" + Uri.EscapeDataString(repository.ToRepositoryPath(documentId))
                    + "&per_page=1&sha=" + Uri.EscapeDataString(repository.Reference);
                using HttpResponseMessage response = await SendAsync(repository, repository.ApiUrl("commits?" + query), token);
                if (!response.IsSuccessStatusCode)
                {
                    Volatile.Write(ref failure, IsRateLimited(response)
                        ? "The rate limit is reached. " + DescribeReset(response)
                        : $"HTTP {(int)response.StatusCode}.");
                    return;
                }

                List<CommitItem> commits = await ReadJsonAsync<List<CommitItem>>(response, repository, context, token);
                Commit? commit = commits.FirstOrDefault()?.Commit;
                listing.Dates[documentId] = commit?.Committer?.Date ?? commit?.Author?.Date;
            });

        if (failure is not null)
        {
            _logger.LogWarning(
                "GitHub did not return the modified date of every document of collection '{Collection}': {Failure}",
                context.CollectionAlias,
                failure);
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        Repository repository,
        Uri url,
        CancellationToken cancellationToken,
        string accept = JsonMediaType,
        EntityTagHeaderValue? etag = null,
        HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("Umbraco.Community.DocumentHub", null)); // Required by GitHub.
        request.Headers.Add("X-GitHub-Api-Version", ApiVersion);
        if (etag is not null)
        {
            request.Headers.IfNoneMatch.Add(etag);
        }

        if (repository.PersonalAccessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", repository.PersonalAccessToken);
        }

        HttpClient client = _httpClientFactory.CreateClient(HttpClientName);
        return await client.SendAsync(request, completion, cancellationToken);
    }

    private void EnsureSuccess(HttpResponseMessage response, Repository repository, DocumentSourceContext context)
    {
        int status = (int)response.StatusCode;

        if (IsRateLimited(response))
        {
            string advice = repository.PersonalAccessToken is null ? " Configure a token to get a higher limit." : string.Empty;
            throw new DocumentSourceException(
                $"The GitHub rate limit is reached for {repository.Description} for collection '{context.CollectionAlias}' (HTTP {status}). {DescribeReset(response)}{advice}");
        }

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new DocumentSourceException(
                $"GitHub refused access to {repository.Description} for collection '{context.CollectionAlias}' (HTTP {status}). "
                + "Check that the token is valid, has not expired and has read access to the contents of the repository.");
        }

        if (status is >= 300 and < 400)
        {
            throw new DocumentSourceException(
                $"GitHub redirected the request for {repository.Description} for collection '{context.CollectionAlias}' (HTTP {status}). "
                + "The repository may have been renamed or moved: update its settings.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new DocumentSourceException(
                $"GitHub returned HTTP {status} for {repository.Description} for collection '{context.CollectionAlias}'.");
        }
    }

    /// <summary>Whether the primary (no requests remaining) or secondary (retry later) rate limit is reached.</summary>
    private static bool IsRateLimited(HttpResponseMessage response)
        => response.StatusCode == HttpStatusCode.TooManyRequests
            || (response.StatusCode == HttpStatusCode.Forbidden
                && (GetHeader(response, "X-RateLimit-Remaining") == "0" || response.Headers.RetryAfter is not null));

    private string DescribeReset(HttpResponseMessage response)
    {
        DateTimeOffset? reset = null;
        if (response.Headers.RetryAfter is { } retryAfter)
        {
            reset = retryAfter.Date ?? _timeProvider.GetUtcNow() + retryAfter.Delta;
        }
        else if (long.TryParse(GetHeader(response, "X-RateLimit-Reset"), NumberStyles.None, CultureInfo.InvariantCulture, out long seconds)
            && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds())
        {
            reset = DateTimeOffset.FromUnixTimeSeconds(seconds);
        }

        return reset is null
            ? "GitHub did not say when it resets."
            : string.Create(CultureInfo.InvariantCulture, $"It resets at {reset.Value.UtcDateTime:yyyy-MM-dd HH:mm:ss} UTC.");
    }

    private static string? GetHeader(HttpResponseMessage response, string name)
        => response.Headers.TryGetValues(name, out IEnumerable<string>? values) ? values.FirstOrDefault() : null;

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, Repository repository, DocumentSourceContext context, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken)
                ?? throw new JsonException("Empty response.");
        }
        catch (JsonException exception)
        {
            throw new DocumentSourceException(
                $"GitHub returned an unexpected response for {repository.Description} for collection '{context.CollectionAlias}'.",
                exception);
        }
    }

    private static DocumentMetadata CreateMetadata(Repository repository, Listing listing, string documentId, GitFile file)
    {
        string fileName = documentId[(documentId.LastIndexOf('/') + 1)..];
        return new DocumentMetadata
        {
            Id = documentId,
            FileName = fileName,
            DisplayName = Path.GetFileNameWithoutExtension(fileName),
            MimeType = DocumentMimeTypes.GetMimeType(fileName),
            Size = file.Size,
            Modified = listing.Dates.GetValueOrDefault(documentId),
            SourceUrl = repository.WebUrl(documentId),
            Version = file.Sha,
        };
    }

    /// <summary>The documents of a collection at one moment. <c>Dates</c> is filled when dates are needed.</summary>
    private sealed record Listing(
        string Fingerprint,
        EntityTagHeaderValue? ETag,
        DateTimeOffset Validated,
        IReadOnlyDictionary<string, GitFile> Files,
        ConcurrentDictionary<string, DateTimeOffset?> Dates);

    private sealed record GitFile(string Sha, long? Size);

    /// <summary>The validated settings of one collection.</summary>
    private sealed class Repository
    {
        private Uri _baseUrl = null!;
        private string _owner = null!;
        private string _repository = null!;

        public string Root { get; private init; } = "/";

        public bool IncludeSubdirectories { get; private init; }

        public string? PersonalAccessToken { get; private init; }

        /// <summary>The configured branch, or <c>HEAD</c>: the default branch.</summary>
        public string Reference { get; private init; } = "HEAD";

        /// <summary>A hash of everything that determines the listing, so the token itself is not kept.</summary>
        public string Fingerprint { get; private init; } = string.Empty;

        public string Description => $"repository '{_owner}/{_repository}'" + (Reference == "HEAD" ? string.Empty : $" (branch '{Reference}')");

        public static Repository From(DocumentSourceContext context)
        {
            GitHubDocumentSourceSettings settings = context.GetSettings<GitHubDocumentSourceSettings>();
            string Required(string? value, string name) => string.IsNullOrWhiteSpace(value)
                ? throw new DocumentSourceException($"Collection '{context.CollectionAlias}' has no Settings:{name} for the {SourceAlias} source.")
                : value.Trim();

            string baseUrl = string.IsNullOrWhiteSpace(settings.BaseUrl) ? DefaultBaseUrl : settings.BaseUrl.Trim();
            if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/", UriKind.Absolute, out Uri? parsedBaseUrl) || parsedBaseUrl.Scheme != Uri.UriSchemeHttps)
            {
                throw new DocumentSourceException($"Collection '{context.CollectionAlias}' has an invalid Settings:BaseUrl: use an absolute HTTPS URL.");
            }

            // Checked here, because the exception for an invalid header can contain its value.
            string? token = string.IsNullOrWhiteSpace(settings.PersonalAccessToken) ? null : settings.PersonalAccessToken.Trim();
            if (token is not null && token.Any(character => character is <= ' ' or > '~'))
            {
                throw new DocumentSourceException($"Collection '{context.CollectionAlias}' has an invalid Settings:PersonalAccessToken: it contains characters that are not allowed.");
            }

            string owner = Required(settings.Owner, nameof(settings.Owner));
            string repository = Required(settings.Repository, nameof(settings.Repository));
            string reference = string.IsNullOrWhiteSpace(settings.Branch) ? "HEAD" : settings.Branch.Trim();
            string root = RepositoryPath.NormalizeRoot(settings.Path)
                ?? throw new DocumentSourceException($"Collection '{context.CollectionAlias}' has an invalid Settings:Path: use a directory such as /docs.");

            string[] fingerprint =
            [
                parsedBaseUrl.AbsoluteUri, owner, repository, reference, root, settings.IncludeSubdirectories.ToString(), token ?? string.Empty,
                .. context.FileExtensions.Select(extension => extension.ToLowerInvariant()).Order(StringComparer.Ordinal),
            ];

            return new Repository
            {
                _baseUrl = parsedBaseUrl,
                _owner = owner,
                _repository = repository,
                Reference = reference,
                Root = root,
                IncludeSubdirectories = settings.IncludeSubdirectories,
                PersonalAccessToken = token,
                Fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', fingerprint)))),
            };
        }

        public Uri ApiUrl(string resource)
            => new(_baseUrl, $"repos/{Uri.EscapeDataString(_owner)}/{Uri.EscapeDataString(_repository)}/{resource}");

        public Uri WebUrl(string documentId) => new(
            GetWebBaseUrl(),
            $"{Uri.EscapeDataString(_owner)}/{Uri.EscapeDataString(_repository)}/blob/{EscapePath(Reference)}/{EscapePath(ToRepositoryPath(documentId))}");

        /// <summary>The path as GitHub uses it: relative to the repository root, without a leading slash.</summary>
        public string ToRepositoryPath(string documentId) => Root == "/" ? documentId : Root[1..] + "/" + documentId;

        /// <summary>
        /// Converts a path returned by GitHub to a document ID, or <c>null</c> when it is not a document of this
        /// collection (outside the directory, hidden, or in a subdirectory when those are not included).
        /// </summary>
        public string? ToDocumentId(string? path)
        {
            string prefix = ToRepositoryPath(string.Empty);
            if (path is null || !path.StartsWith(prefix, StringComparison.Ordinal))
            {
                return null;
            }

            string documentId = path[prefix.Length..];
            return RepositoryPath.IsValidDocumentId(documentId, IncludeSubdirectories) ? documentId : null;
        }

        /// <summary>
        /// Derives the web URL from the API URL: <c>https://api.github.com</c> belongs to <c>https://github.com</c>, and
        /// <c>https://host/api/v3</c> (Enterprise Server) to <c>https://host</c>.
        /// </summary>
        private Uri GetWebBaseUrl()
        {
            const string enterprisePath = "/api/v3/";
            var builder = new UriBuilder(_baseUrl);
            if (builder.Path.EndsWith(enterprisePath, StringComparison.OrdinalIgnoreCase))
            {
                builder.Path = builder.Path[..^enterprisePath.Length] + "/";
            }
            else if (builder.Host.StartsWith("api.", StringComparison.OrdinalIgnoreCase))
            {
                builder.Host = builder.Host["api.".Length..];
            }

            return builder.Uri;
        }

        private static string EscapePath(string path) => string.Join('/', path.Split('/').Select(Uri.EscapeDataString));
    }

    // Shapes of the GitHub REST API (only the fields used).
    private sealed class Tree
    {
        [System.Text.Json.Serialization.JsonPropertyName("tree")]
        public List<TreeEntry>? Entries { get; set; }

        public bool Truncated { get; set; }
    }

    private sealed class TreeEntry
    {
        public string? Path { get; set; }

        public string? Mode { get; set; }

        public string? Type { get; set; }

        public string? Sha { get; set; }

        public long? Size { get; set; }
    }

    private sealed class CommitItem
    {
        public Commit? Commit { get; set; }
    }

    private sealed class Commit
    {
        public GitUserDate? Author { get; set; }

        public GitUserDate? Committer { get; set; }
    }

    private sealed class GitUserDate
    {
        public DateTimeOffset? Date { get; set; }
    }
}
