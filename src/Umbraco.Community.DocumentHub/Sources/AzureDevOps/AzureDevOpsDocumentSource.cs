using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Umbraco.Community.DocumentHub.Sources.AzureDevOps;

/// <summary>
/// Serves documents from a directory in an Azure DevOps Git repository, read at request time through the Git REST API.
/// </summary>
/// <remarks>
/// Document IDs are paths relative to the configured directory, using <c>/</c> as separator. Requested IDs are treated
/// as untrusted: only plain relative paths inside the directory, with an allowed extension, are requested. The personal
/// access token is only sent to the configured HTTPS service and never logged or returned.
/// </remarks>
public sealed class AzureDevOpsDocumentSource : IDocumentSource
{
    /// <summary>The alias of this source.</summary>
    public const string SourceAlias = "azureDevOps";

    /// <summary>The name of the <see cref="HttpClient"/> used by this source.</summary>
    public const string HttpClientName = "Umbraco.Community.DocumentHub.AzureDevOps";

    private const string ApiVersion = "7.1";
    private const string DefaultBaseUrl = "https://dev.azure.com";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="AzureDevOpsDocumentSource"/> class.
    /// </summary>
    /// <param name="httpClientFactory">Creates the HTTP client named <see cref="HttpClientName"/>.</param>
    public AzureDevOpsDocumentSource(IHttpClientFactory httpClientFactory) => _httpClientFactory = httpClientFactory;

    /// <inheritdoc />
    public string Alias => SourceAlias;

    /// <inheritdoc />
    public async Task<IReadOnlyList<DocumentMetadata>> GetDocumentsAsync(DocumentSourceContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        Repository repository = Repository.From(context);

        string query = "scopePath=" + Uri.EscapeDataString(repository.Root)
            + "&recursionLevel=" + (repository.IncludeSubdirectories ? "Full" : "OneLevel")
            + "&latestProcessedChange=true"
            + repository.VersionQuery;

        using HttpResponseMessage response = await SendAsync(repository, repository.ApiUrl("items", query), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new DocumentSourceException(
                $"Azure DevOps could not find {repository.Description} or its directory '{repository.Root}' (HTTP 404) for collection '{context.CollectionAlias}'.");
        }

        EnsureSuccess(response, repository, context);
        ItemList list = await ReadJsonAsync<ItemList>(response, repository, context, cancellationToken);

        var documents = new List<DocumentMetadata>();
        foreach (Item item in list.Value ?? [])
        {
            if (item.IsFolder
                || !string.Equals(item.GitObjectType, "blob", StringComparison.OrdinalIgnoreCase)
                || repository.ToDocumentId(item.Path) is not { } documentId
                || !context.IsAllowedFileExtension(documentId))
            {
                continue;
            }

            documents.Add(CreateMetadata(repository, documentId, item, size: null));
        }

        return documents;
    }

    /// <inheritdoc />
    public async Task<DocumentContent?> GetContentAsync(DocumentSourceContext context, string documentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        Repository repository = Repository.From(context);

        if (!Repository.IsValidDocumentId(documentId, repository.IncludeSubdirectories) || !context.IsAllowedFileExtension(documentId))
        {
            return null;
        }

        // Resolve the item first: it must be a file in the configured directory, and it gives the blob and its last commit.
        string itemQuery = "path=" + Uri.EscapeDataString(repository.ToRepositoryPath(documentId))
            + "&latestProcessedChange=true&$format=json"
            + repository.VersionQuery;

        Item? item;
        using (HttpResponseMessage response = await SendAsync(repository, repository.ApiUrl("items", itemQuery), cancellationToken))
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            EnsureSuccess(response, repository, context);
            item = await ReadJsonAsync<Item>(response, repository, context, cancellationToken);
        }

        if (item.IsFolder
            || !string.Equals(item.GitObjectType, "blob", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(item.ObjectId)
            || repository.ToDocumentId(item.Path) is null)
        {
            return null;
        }

        HttpResponseMessage blobResponse = await SendAsync(
            repository,
            repository.ApiUrl("blobs/" + Uri.EscapeDataString(item.ObjectId), "$format=octetstream"),
            cancellationToken,
            HttpCompletionOption.ResponseHeadersRead);
        try
        {
            if (blobResponse.StatusCode == HttpStatusCode.NotFound)
            {
                blobResponse.Dispose();
                return null;
            }

            EnsureSuccess(blobResponse, repository, context);
            Stream stream = await blobResponse.Content.ReadAsStreamAsync(cancellationToken);
            DocumentMetadata metadata = CreateMetadata(repository, documentId, item, blobResponse.Content.Headers.ContentLength);
            return new DocumentContent(metadata, new ResponseStream(stream, blobResponse));
        }
        catch
        {
            blobResponse.Dispose();
            throw;
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        Repository repository,
        Uri url,
        CancellationToken cancellationToken,
        HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrEmpty(repository.PersonalAccessToken))
        {
            string credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(":" + repository.PersonalAccessToken));
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        }

        HttpClient client = _httpClientFactory.CreateClient(HttpClientName);
        return await client.SendAsync(request, completion, cancellationToken);
    }

    private static void EnsureSuccess(HttpResponseMessage response, Repository repository, DocumentSourceContext context)
    {
        int status = (int)response.StatusCode;

        // Azure DevOps answers a missing or invalid token with a sign-in page: a redirect or a 203 with HTML.
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NonAuthoritativeInformation
            || status is >= 300 and < 400)
        {
            throw new DocumentSourceException(
                $"Azure DevOps refused access to {repository.Description} for collection '{context.CollectionAlias}' (HTTP {status}). "
                + "Check that the personal access token is valid and has the Code (Read) scope.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new DocumentSourceException(
                $"Azure DevOps returned HTTP {status} for {repository.Description} for collection '{context.CollectionAlias}'.");
        }
    }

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
                $"Azure DevOps returned an unexpected response for {repository.Description} for collection '{context.CollectionAlias}'.",
                exception);
        }
    }

    private static DocumentMetadata CreateMetadata(Repository repository, string documentId, Item item, long? size)
    {
        string fileName = documentId[(documentId.LastIndexOf('/') + 1)..];
        Commit? change = item.LatestProcessedChange;
        return new DocumentMetadata
        {
            Id = documentId,
            FileName = fileName,
            DisplayName = System.IO.Path.GetFileNameWithoutExtension(fileName),
            MimeType = DocumentMimeTypes.GetMimeType(fileName),
            Size = size,
            Modified = change?.Committer?.Date ?? change?.Author?.Date,
            SourceUrl = repository.WebUrl(documentId),
            Version = item.ObjectId,
        };
    }

    /// <summary>The validated settings of one collection.</summary>
    private sealed class Repository
    {
        private Uri _baseUrl = null!;
        private string _organization = null!;
        private string _project = null!;
        private string _repository = null!;
        private string? _branch;

        public string Root { get; private init; } = "/";

        public bool IncludeSubdirectories { get; private init; }

        public string? PersonalAccessToken { get; private init; }

        public string Description => $"repository '{_repository}' in '{_organization}/{_project}'";

        public string VersionQuery => string.IsNullOrEmpty(_branch)
            ? "&api-version=" + ApiVersion
            : "&versionDescriptor.version=" + Uri.EscapeDataString(_branch) + "&versionDescriptor.versionType=branch&api-version=" + ApiVersion;

        public static Repository From(DocumentSourceContext context)
        {
            AzureDevOpsDocumentSourceSettings settings = context.GetSettings<AzureDevOpsDocumentSourceSettings>();
            string Required(string? value, string name) => string.IsNullOrWhiteSpace(value)
                ? throw new DocumentSourceException($"Collection '{context.CollectionAlias}' has no Settings:{name} for the {SourceAlias} source.")
                : value.Trim();

            string baseUrl = string.IsNullOrWhiteSpace(settings.BaseUrl) ? DefaultBaseUrl : settings.BaseUrl.Trim();
            if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/", UriKind.Absolute, out Uri? parsedBaseUrl) || parsedBaseUrl.Scheme != Uri.UriSchemeHttps)
            {
                throw new DocumentSourceException($"Collection '{context.CollectionAlias}' has an invalid Settings:BaseUrl: use an absolute HTTPS URL.");
            }

            return new Repository
            {
                _baseUrl = parsedBaseUrl,
                _organization = Required(settings.Organization, nameof(settings.Organization)),
                _project = Required(settings.Project, nameof(settings.Project)),
                _repository = Required(settings.Repository, nameof(settings.Repository)),
                _branch = string.IsNullOrWhiteSpace(settings.Branch) ? null : settings.Branch.Trim(),
                Root = NormalizeRoot(settings.Path)
                    ?? throw new DocumentSourceException($"Collection '{context.CollectionAlias}' has an invalid Settings:Path: use a directory such as /docs."),
                IncludeSubdirectories = settings.IncludeSubdirectories,
                PersonalAccessToken = string.IsNullOrWhiteSpace(settings.PersonalAccessToken) ? null : settings.PersonalAccessToken.Trim(),
            };
        }

        public Uri ApiUrl(string resource, string query) => new(
            _baseUrl,
            $"{Uri.EscapeDataString(_organization)}/{Uri.EscapeDataString(_project)}/_apis/git/repositories/{Uri.EscapeDataString(_repository)}/{resource}?{query}");

        public Uri WebUrl(string documentId)
        {
            string query = "path=" + Uri.EscapeDataString(ToRepositoryPath(documentId))
                + (string.IsNullOrEmpty(_branch) ? string.Empty : "&version=GB" + Uri.EscapeDataString(_branch));
            return new Uri(_baseUrl, $"{Uri.EscapeDataString(_organization)}/{Uri.EscapeDataString(_project)}/_git/{Uri.EscapeDataString(_repository)}?{query}");
        }

        public string ToRepositoryPath(string documentId) => Root == "/" ? "/" + documentId : Root + "/" + documentId;

        /// <summary>
        /// Converts a path returned by Azure DevOps to a document ID, or <c>null</c> when it is not a document of this
        /// collection (outside the directory, hidden, or in a subdirectory when those are not included).
        /// </summary>
        public string? ToDocumentId(string? repositoryPath)
        {
            if (string.IsNullOrEmpty(repositoryPath))
            {
                return null;
            }

            string prefix = Root == "/" ? "/" : Root + "/";
            if (!repositoryPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string documentId = repositoryPath[prefix.Length..];
            return IsValidDocumentId(documentId, IncludeSubdirectories) ? documentId : null;
        }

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
        internal static string? NormalizeRoot(string? path)
        {
            string trimmed = (path ?? string.Empty).Trim().Trim('/');
            if (trimmed.Length == 0)
            {
                return "/";
            }

            return IsValidDocumentId(trimmed, includeSubdirectories: true) ? "/" + trimmed : null;
        }
    }

    /// <summary>Disposes the HTTP response together with its content stream.</summary>
    private sealed class ResponseStream(Stream inner, HttpResponseMessage response) : Stream
    {
        public override bool CanRead => inner.CanRead;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);

        public override int Read(Span<byte> buffer) => inner.Read(buffer);

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => inner.ReadAsync(buffer, cancellationToken);

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => inner.ReadAsync(buffer, offset, count, cancellationToken);

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
                response.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    // Shapes of the Azure DevOps Git REST API (only the fields used).
    private sealed class ItemList
    {
        public List<Item>? Value { get; set; }
    }

    private sealed class Item
    {
        public string? ObjectId { get; set; }

        public string? GitObjectType { get; set; }

        public string? Path { get; set; }

        public bool IsFolder { get; set; }

        public Commit? LatestProcessedChange { get; set; }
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
