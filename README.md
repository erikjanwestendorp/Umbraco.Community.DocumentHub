# Umbraco.Community.DocumentHub
An extensible document hub for the Umbraco Backoffice. Bring release notes, user guides and documentation into Umbraco, regardless of their source or file format.

## Getting started

1. Add the `Umbraco.Community.DocumentHub` package to an Umbraco 17 site (it brings `Umbraco.Community.DocumentHub.Assets` along). Only prereleases are on NuGet for now, so give the version, and let its major match your Umbraco major: `dotnet add package Umbraco.Community.DocumentHub --version "17.0.0-*"` installs the latest prerelease for Umbraco 17.
2. Configure one or more collections in `Umbraco:DocumentHub` (see [Configuration](#configuration)). DocumentHub registers itself through a composer; no code is needed.
3. Put the documents where the collection's source reads them, for example a folder for the `fileSystem` source or a folder in a Git repository for the `azureDevOps` and `gitHub` sources, or a folder in the Media section for the `media` source.
4. Log in to the backoffice: the DocumentHub button appears in the header, next to search.

A typical setup has release notes from Azure DevOps next to user guides from the site itself. Both collections use the same list, the same viewers and the same document modal; only their configuration differs:

```json
"Collections": [
  {
    "Alias": "userGuides",
    "Name": "User guides",
    "Source": "fileSystem",
    "Settings": { "Path": "Documentation/UserGuides", "IncludeSubdirectories": true },
    "FileExtensions": [".md", ".pdf"]
  },
  {
    "Alias": "releaseNotes",
    "Name": "Release notes",
    "Source": "azureDevOps",
    "Settings": { "Organization": "my-organization", "Project": "my-project", "Repository": "my-repository", "Path": "/docs/release-notes" },
    "FileExtensions": [".md"],
    "SortBy": "Modified",
    "SortDirection": "Descending"
  }
]
```

The example site only configures `userGuides`, so it runs without an Azure DevOps account. To try the second collection, add it to `appsettings.json` locally and set the token in user secrets, as described under [Azure DevOps source](#azure-devops-source-azuredevops).

## Repository structure

```text
Umbraco.Community.DocumentHub.slnx
Directory.Build.props        Shared build settings (net10.0, nullable, implicit usings)
Directory.Packages.props     Central package versions (Umbraco.* as a major range)
src/
  Umbraco.Community.DocumentHub/              The NuGet package: sources, configuration, API
  Umbraco.Community.DocumentHub.Assets/       Static backoffice assets (App_Plugins/DocumentHub), packed separately
  Umbraco.Community.DocumentHub.Client/       Backoffice client (Vite, Lit, TypeScript), builds into Assets/wwwroot
tests/
  Umbraco.Community.DocumentHub.Tests/        NUnit tests
examples/
  Umbraco.Community.DocumentHub.Site.17.x/    Umbraco 17 example site
pipelines/
  publish.yml                                 Publish pipeline (placeholder)
```

Each branch has the example site of its Umbraco major (`Site.17.x` on `main`, `Site.18.x` on `v18`, `Site.19.x` on `v19`). The example site references the local package project and pins its own exact Umbraco version in `examples/<site>/Directory.Packages.props`.

### Backoffice client

Building the Assets project runs `npm ci` (when `node_modules` is missing) and `npm run build` in the Client folder, so Node.js is required for a full build. The output in `Assets/wwwroot` is not tracked by git. Use `-p:SkipClientBuild=true` to skip the npm build when `wwwroot` is already up to date. During client development, run `npm run watch` in `src/Umbraco.Community.DocumentHub.Client`. Run the client unit tests with `npm test` in the same folder.

## Configuration

DocumentHub is configured in the `Umbraco:DocumentHub` section of appsettings. The configuration is validated when it is first used; errors are logged at start-up and do not stop the site.

```json
{
  "Umbraco": {
    "DocumentHub": {
      "Title": "Documentation",
      "Icon": "icon-book-alt",
      "Collections": [
        {
          "Alias": "userGuides",
          "Name": "User guides",
          "Source": "fileSystem",
          "Settings": { "Path": "Documentation/UserGuides" },
          "FileExtensions": [".md", ".pdf"],
          "SortBy": "Name",
          "SortDirection": "Ascending"
        }
      ]
    }
  }
}
```

| Setting | Description |
|---|---|
| `Title`, `Icon` | Header app title and icon. Defaults: `Documentation`, `icon-book-alt`. |
| `CacheDuration` | How long the document list of a collection is cached in memory, as a time span. Default `00:05:00`; `00:00:00` disables caching; at most `1.00:00:00`. |
| `MaxFileSize` | The largest document that is served, in bytes. Default `52428800` (50 MB). |
| `Collections[].Alias` | Unique (case-insensitive) alias: letters, digits, `-`, `_`, starting with a letter. |
| `Collections[].Name` | Name shown to users. |
| `Collections[].Source` | Alias of a registered document source. |
| `Collections[].Settings` | Source-specific settings. A value can refer to another configuration key; never put credentials in `appsettings.json` (see [Secrets](#secrets)). |
| `Collections[].FileExtensions` | Allowed extensions, at least one, such as `.md`. |
| `Collections[].MaxFileSize` | Optional: overrides `MaxFileSize` for this collection. |
| `Collections[].SortBy`, `SortDirection` | Default sorting: `Name`, `FileName`, `Size` or `Modified`; `Ascending` or `Descending`. Documents without a value for the sort field (e.g. no modified date) always come last; ties are ordered by name and then ID. |

### Secrets

Never put a credential, such as a token, in `appsettings.json`. Refer to another configuration key instead: a value in `Settings` that starts with `$` is replaced by the value of that key. This works for every setting of every source, custom sources included.

```json
"Settings": {
  "Owner": "my-org",
  "Repository": "docs",
  "PersonalAccessToken": "$DocumentHub:Secrets:ReleaseNotesToken"
}
```

Then supply `DocumentHub:Secrets:ReleaseNotesToken` through any configuration provider. You can choose the key yourself:

| Where | How |
|---|---|
| Locally | User secrets, in the folder of the site: `dotnet user-secrets set "DocumentHub:Secrets:ReleaseNotesToken" "<token>"` |
| Server | The environment variable `DocumentHub__Secrets__ReleaseNotesToken` |
| Umbraco Cloud | A secret named `DocumentHub__Secrets__ReleaseNotesToken`. Cloud refuses names that start with the reserved word `Umbraco`, so a secret cannot be set directly on `Umbraco:DocumentHub:...`. |
| Azure Key Vault | A secret named `DocumentHub--Secrets--ReleaseNotesToken`, when the site reads its configuration from Key Vault |

- Write `$$` for a value that really starts with `$`: `$$docs` becomes `$docs`.
- When the key is missing or empty, the DocumentHub configuration is invalid: the log names the setting and the key, and DocumentHub shows an error until it is fixed. The site itself keeps running. Values are never logged.
- A changed value is used as soon as the configuration provider reloads it. Environment variables are only read when the site starts.

### Caching and security

- **Caching.** The document list of each collection is kept in memory for `CacheDuration`; filtering and sorting run on every request. Entries are keyed by collection and by a hash of the collection's source configuration (source, settings, file extensions, default sort field), so a configuration change is picked up at once and no setting (such as a token) is stored in a key. All users with access get the same list: sources do not receive the user, so there is no per-user scope. Concurrent requests share one source call; failures are not cached. The cache is per server: in a load-balanced setup each server has its own. Document content is not cached on the server; the browser revalidates it with `ETag` and `Last-Modified`.
- **Access.** Every endpoint requires the `DocumentHub.Access` policy, which by default is Umbraco's backoffice access policy; other requests get 401. A document ID is only resolved within the collection in the URL, so a document of another collection gives 404.
- **Files.** Only the configured extensions are listed and served. The file system source rejects absolute paths, traversal, hidden files and links that leave the root. Documents above `MaxFileSize` give 413; for sources that cannot tell the size up front, the response is cut off at the limit.
- **Failures.** Source failures (including unexpected errors such as network errors) give 502 with a generic message; the details are logged. DocumentHub never logs or returns collection settings. Document content is served with `nosniff` and a sandboxing `Content-Security-Policy`.

### File system source (`fileSystem`)

Serves documents from a directory on the server.

| Setting | Description |
|---|---|
| `Path` | Root directory. A relative path is resolved against the application's content root. Required. |
| `IncludeSubdirectories` | Also list documents in subdirectories. Default `false`. |

Document IDs are paths relative to `Path` with `/` as separator. Requests for absolute paths, `..` or `.` segments, hidden files or folders (starting with `.` or marked hidden/system) and symbolic links or junctions that resolve outside `Path` are rejected.

### Azure DevOps source (`azureDevOps`)

Serves documents from a directory in an Azure DevOps Git repository. Documents are read through the Git REST API when they are requested (and cached for `CacheDuration`), so a new commit shows up without importing anything into Umbraco or deploying the site.

| Setting | Description |
|---|---|
| `Organization`, `Project`, `Repository` | Where the repository is. The repository can be a name or an ID. Required. |
| `Branch` | The branch to read. Defaults to the repository's default branch. |
| `Path` | The directory, such as `/docs/release-notes`. Defaults to the repository root. |
| `IncludeSubdirectories` | `true` to include documents in subdirectories; their IDs keep the relative path. Default `false`. |
| `PersonalAccessToken` | A personal access token with only the **Code (Read)** scope. Leave it out for public projects. |
| `BaseUrl` | For Azure DevOps Server, such as `https://devops.example.com/tfs`. Defaults to `https://dev.azure.com`. Must use HTTPS. |

```json
{
  "Alias": "releaseNotes",
  "Name": "Release notes",
  "Source": "azureDevOps",
  "Settings": {
    "Organization": "my-organization",
    "Project": "my-project",
    "Repository": "my-repository",
    "Branch": "main",
    "Path": "/docs/release-notes"
  },
  "FileExtensions": [".md"],
  "SortBy": "Modified",
  "SortDirection": "Descending"
}
```

Keep the token out of `appsettings.json`: refer to another configuration key, as described under [Secrets](#secrets), or set the setting itself outside `appsettings.json`. For the latter, locally, store it in user secrets (the example site has a `UserSecretsId`); the index is the position of the collection in `Collections`:

```sh
dotnet user-secrets set "Umbraco:DocumentHub:Collections:1:Settings:PersonalAccessToken" "<token>" --project examples/Umbraco.Community.DocumentHub.Site.17.x
```

On a server use an environment variable (`Umbraco__DocumentHub__Collections__1__Settings__PersonalAccessToken`) or Azure Key Vault. This key changes with the position of the collection, and cannot be used on Umbraco Cloud.

- The token is sent only to `BaseUrl`, over HTTPS, as basic authentication. Redirects are not followed, so it never goes anywhere else.
- **Modified** is the date of the last commit that changed the file. The size is only known when a document is opened. **Open source** links to the file in the Azure DevOps web UI.
- A refused token (401, 403, or Azure DevOps' sign-in page) and other upstream failures show the collection's error state and are logged without the token. Requests time out after 30 seconds.

### GitHub source (`gitHub`)

Serves documents from a directory in a public or private GitHub repository. Documents are read through the GitHub REST API when they are requested (and cached for `CacheDuration`).

| Setting | Description |
|---|---|
| `Owner`, `Repository` | The user or organization that owns the repository, and its name. Required. |
| `Branch` | The branch to read. Defaults to the repository's default branch. |
| `Path` | The directory, such as `/docs/release-notes` (case-sensitive). Defaults to the repository root. |
| `IncludeSubdirectories` | `true` to include documents in subdirectories; their IDs keep the relative path. Default `false`. |
| `PersonalAccessToken` | Required for private repositories, recommended for public ones (see [Rate limits](#github-rate-limits)). |
| `BaseUrl` | The API URL of GitHub Enterprise Server, such as `https://github.example.com/api/v3`. Defaults to `https://api.github.com`. Must use HTTPS. |

```json
{
  "Alias": "releaseNotes",
  "Name": "Release notes",
  "Source": "gitHub",
  "Settings": {
    "Owner": "my-org",
    "Repository": "docs",
    "Branch": "main",
    "Path": "/docs/release-notes"
  },
  "FileExtensions": [".md"],
  "SortBy": "Modified",
  "SortDirection": "Descending"
}
```

**Token.** Create a [fine-grained personal access token](https://github.com/settings/personal-access-tokens) that is limited to the repository, with only the **Contents: Read-only** permission. A classic token with the `repo` scope also works, but gives write access to all your repositories; use it only when a fine-grained token is not possible. Keep the token out of `appsettings.json`: refer to it as described under [Secrets](#secrets).

- The token is sent only to `BaseUrl`, over HTTPS, as a bearer token. Redirects are not followed, so a renamed repository shows an error until its settings are updated.
- The list and the documents opened from it come from the same commit. **Open source** links to the file on GitHub (for Enterprise Server, on the host of `BaseUrl`).
- A missing, expired or wrong token gives 401, or 404 for a private repository. This and other failures show the collection's error state and are logged without the token. Requests time out after 30 seconds.
- GitHub returns an incomplete file list for very large repositories (more than 100,000 files). DocumentHub then lists what it got and logs a warning.

#### GitHub rate limits

Without a token GitHub allows 60 requests an hour per IP address, shared with everything else on the same server or hosting platform. With a token this is 5,000 an hour. Use a token for public repositories too, unless you only have a small site to try out.

- Reading a list costs one request, and opening a document one more. An unchanged list is revalidated with its `ETag`, which does not count against the limit when a token is used.
- **Modified** is the date of the last commit that changed the file. GitHub needs a request per file for it, so the dates are only read when the collection's configured `SortBy` is `Modified`; otherwise the column stays empty. The dates are kept in memory and read again only for changed files. The first list of a large collection therefore takes longer, and can use up the limit when there is no token.
- When the limit is reached, DocumentHub keeps showing the last list and logs a warning with the time the limit resets. Dates that could not be read stay empty until the list is read again. Without an earlier list, and for opening documents, the error state is shown.

### Media source (`media`)

Serves documents from the Media section of Umbraco, so editors can manage them in the backoffice.

| Setting | Description |
|---|---|
| `Folder` | The key (GUID) of a media folder. Optional; without it, the collection starts at the root of the Media section. |
| `IncludeSubdirectories` | `true` to include documents in subfolders. Default `false`. |

```json
{
  "Alias": "manuals",
  "Name": "Manuals",
  "Source": "media",
  "Settings": {
    "Folder": "11111111-2222-3333-4444-555555555555",
    "IncludeSubdirectories": true
  },
  "FileExtensions": [".pdf", ".md"]
}
```

To find the key, open the folder in the Media section: it is the GUID after `edit/` in the URL (`/umbraco/section/media/workspace/media/edit/<key>`). The key stays the same when the folder is renamed or moved.

- **Storage.** Files are read through Umbraco's own media file system, so the source works with files on disk and with storage providers that replace it, such as `Umbraco.StorageProviders.AzureBlob`. It has no storage settings of its own.
- **Access.** Everyone with access to DocumentHub sees these documents, also users whose media start node does not include the folder. Set `Folder`, and do not include the whole Media section when it holds files that not every backoffice user may read.
- The list shows the name of the media item. **Modified** is the date the media item was last changed. Items in the recycle bin are not shown. Changes show up after `CacheDuration` at most.
- Document IDs are the keys of the media items, not paths, so relative links and images in Markdown documents do not work with this source. There is no **Open source** link.

### Custom document sources

A source lists the documents of a collection and returns the content of one document. It knows nothing about the backoffice: viewers only see the normalized metadata and the content, so a new source works with every viewer. Implement `IDocumentSource` and register it in a composer:

```csharp
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Community.DocumentHub.DependencyInjection;
using Umbraco.Community.DocumentHub.Sources;

public sealed class WikiSourceComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) => builder.AddDocumentSource<WikiDocumentSource>();
}

public sealed class WikiDocumentSource : IDocumentSource
{
    public string Alias => "wiki";

    public Task<IReadOnlyList<DocumentMetadata>> GetDocumentsAsync(DocumentSourceContext context, CancellationToken cancellationToken = default)
    {
        WikiSettings settings = context.GetSettings<WikiSettings>();
        // List the documents and keep only those for which context.IsAllowedFileExtension(fileName) is true.
        // Use DocumentMimeTypes.GetMimeType(fileName) for the MIME type.
    }

    public Task<DocumentContent?> GetContentAsync(DocumentSourceContext context, string documentId, CancellationToken cancellationToken = default)
    {
        // documentId is untrusted input: validate it, and return null when it is not a document of this collection.
    }
}
```

- The alias must be unique; collections refer to it in `Source`. The `Settings` of the collection are available through `context.Settings` or bound with `context.GetSettings<T>()`. `context.SortBy` is the configured sort field, so a source can skip dates that are expensive to read.
- Sources are singletons and must be thread-safe. The list is cached by DocumentHub, so a source does not need its own cache.
- Throw `DocumentSourceException` for expected failures (unreachable service, refused credentials); DocumentHub turns any exception into a 502 and logs it. Never put settings such as tokens in exception messages.
- Return a seekable stream, or set `Size`, when you can: DocumentHub then checks `MaxFileSize` before sending anything and sends `Content-Length`.

## Management API

The backoffice reads DocumentHub through its own Management API, at `/umbraco/documenthub/api/v1`. The OpenAPI document is `documenthub` in the Swagger UI (`/umbraco/swagger`).

| Endpoint | Description |
|---|---|
| `GET configuration` | Header title and icon, and the collections (alias, name, default sorting). Source settings are never returned. |
| `GET collection/{collectionAlias}/document?filter=&sortBy=&sortDirection=` | The documents of a collection (`total`, `items`). All parameters are optional: `filter` (at most 200 characters) keeps documents whose name or file name contains the text, ignoring case; `sortBy` and `sortDirection` override the collection's default sorting (same values as in the configuration). `total` counts the filtered documents. |
| `GET collection/{collectionAlias}/document/content?id={id}` | The raw document, with its MIME type, served inline with `X-Content-Type-Options: nosniff` and `Content-Security-Policy: default-src 'none'; sandbox`, so nothing in it can run when the URL is opened directly. Known types: `.md`/`.markdown`, `.pdf`, `.txt` and the raster images `.png`, `.jpg`/`.jpeg`, `.gif`, `.webp`; anything else (including `.svg`) is `application/octet-stream`. |

- Every endpoint requires an authenticated backoffice user, through the `DocumentHub.Access` authorization policy. By default this policy equals Umbraco's backoffice access policy; register your own policy with that name to restrict access further.
- Document IDs are only resolved within the requested collection.
- Unknown collections and documents return `404`. Invalid configuration returns `500` and source failures return `502`; details are logged, not returned.

## Backoffice

DocumentHub adds a button to the backoffice header (next to search). It shows the configured `Title` and `Icon`. Clicking it opens the DocumentHub overlay as a sidebar modal, so the current backoffice page stays where it is; **Close** or Escape returns to it.

- Every configured collection gets a tab; with one collection, no tabs are shown.
- Each tab renders the same native Umbraco collection (`Umbraco.Community.DocumentHub.Collection`) with the same list view. The modal passes the configured collection alias as filter, so a new collection needs configuration only, not UI code.
- The overlay shows a loading state, an empty state (no collections, or no documents in a collection) and an error state with **Try again**, both when the configuration cannot be loaded and when the source of a collection fails.
- Texts are available in English and Dutch.

The native collection works inside a modal without a fallback: in Umbraco 17 collection views are no longer routed, so the collection does not change the backoffice URL. Two parts are DocumentHub's own on top of the defaults: a collection context that remembers a failed request (the default context ignores failures and would show "no documents"), and a collection element that shows the error state.

### Filtering and sorting

Above the list is the native filter field: it filters on document name and file name, ignoring case. Every column header sorts the list; clicking it again reverses the direction. Without a choice, the collection's configured `SortBy`/`SortDirection` applies. Filtering and sorting happen on the server and start on the first page.

The filter text, sort order and page are remembered per collection in the backoffice's interaction memory, for as long as the backoffice is open: they are kept when returning from a document, switching tabs, or closing and reopening the overlay. Only deviations from the configured defaults are remembered.

### Documents

Clicking the name of a document opens it in a second modal on top of the DocumentHub modal. That modal shows the document's name and file name, the document in the viewer that matches it, a **Download** button and, when the source has a link to the document, **Open source**. Only absolute `http`/`https` source links are shown; they open in a new tab with `noopener noreferrer`. Closing the document modal returns to the DocumentHub modal, which is still on the same collection, page and view. When no viewer matches, the modal says so and offers the download instead.

### Viewers

Viewers are backoffice extensions of the type `documentHubViewer`, so a package can add a viewer without changing DocumentHub:

```json
{
  "type": "documentHubViewer",
  "alias": "My.DocumentHubViewer.Word",
  "name": "Word viewer",
  "element": "/App_Plugins/MyPackage/word-viewer.js",
  "weight": 100,
  "meta": {
    "mimeTypes": ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"],
    "fileExtensions": [".docx"]
  }
}
```

The element gets two properties:

| Property | Type | Description |
|---|---|---|
| `document` | object | `collectionAlias`, `id`, `fileName`, `displayName`, `mimeType`, `size`, `created`, `modified`, `sourceUrl` (http(s) or null). |
| `content` | object | `getBlob()` and `getText()`. The content is downloaded once, through the authenticated Management API; a viewer never gets source credentials. Both reject when the content cannot be loaded. |

DocumentHub picks one viewer per document, in this order:

1. The best match: an exact MIME type (`text/markdown`), then a MIME type group (`text/*`), then a file extension (`.md`). MIME types and extensions are compared case-insensitively, MIME type parameters such as `; charset=utf-8` are ignored, and `*/*` is not supported.
2. The highest `weight` (default 0).
3. The alias, in ordinal order, so the result does not depend on the order in which extensions are registered.

DocumentHub includes three viewers. Conditions on viewer manifests are not evaluated.

| Viewer | Matches | Notes |
|---|---|---|
| Markdown | `text/markdown`, `text/x-markdown`, `.md`, `.markdown` | See below. |
| PDF | `application/pdf`, `.pdf` | See below. |
| Plain text | `text/*`, `.txt` (weight -100) | Shows the text as preformatted text, never as HTML. |

#### Markdown viewer

Markdown is rendered with GitHub-flavoured Markdown (headings, lists, tables, code blocks, block quotes, links) by the `marked` library that ships with the backoffice, and the HTML is sanitized with the backoffice's `DOMPurify`. Raw HTML in a document is kept only as far as it is harmless: scripts, event handlers, `style`, forms, frames, `object`/`embed`, SVG and MathML are removed. Documents larger than 1 MB are not rendered; the viewer offers the download instead.

| In the document | What happens |
|---|---|
| `http`/`https` link | Opens in a new tab with `noopener noreferrer`. |
| `mailto:` link | Opens the mail client. |
| `#heading` link | Scrolls to the heading. Headings get GitHub-style ids (`## Editing content` → `#editing-content`). |
| Relative link (`other.md`, `../guide.md`, `/guide.md`) | Opens that document of the same collection in another document modal, with its own viewer. A leading `/` is relative to the collection root. When the document is not in the collection, a message is shown. |
| `https` image | Loaded lazily, without referrer. |
| Inline `data:` PNG, JPEG, GIF or WebP image | Shown. |
| Relative image (`images/screen.png`) | Loaded through the Management API, so only when the file is in the collection and its extension is allowed in `FileExtensions`. |
| Anything else | `javascript:`, `data:` documents, `file:`, `http` images, SVG images and links that leave the collection root are not followed or loaded: links become plain text and images their alt text. |

#### PDF viewer

The PDF is downloaded through the Management API and shown from a local blob URL by the browser's own PDF viewer, so the viewer never talks to the source and no security header is bypassed. The content must start with the PDF signature (`%PDF-`). When the browser has no built-in PDF viewer (`navigator.pdfViewerEnabled` is false), or cannot show it inline, the viewer offers a download instead.

## Known limitations

- **Search** filters on document name and file name only, not on the content of documents.
- **Caching** is in memory and per server: in a load-balanced setup each server has its own cache, and a change can show up at different moments on different servers (at most `CacheDuration` apart).
- **Access** is the same for every collection and every backoffice user that passes the `DocumentHub.Access` policy. There is no per-collection or per-user-group permission yet; register a stricter `DocumentHub.Access` policy to limit who can use DocumentHub at all.
- **Azure DevOps:** only Git repositories (not TFVC), one branch per collection, authentication with a personal access token only (no managed identity or service principal yet). The size of a document is only known when it is opened, and a file that changes between listing and opening is served as it is when opened.
- **GitHub:** one branch per collection, authentication with a personal access token only (no GitHub App yet). Modified dates are only available when the collection is sorted on `Modified` by default.
- **Media:** no relative links and images in Markdown, no **Open source** link, and no check of media start nodes.
- **Large documents:** a document above `MaxFileSize` cannot be opened or downloaded; the list still shows it, and opening or downloading it shows a "too large" message. Markdown above 1 MB is offered as a download instead of being rendered.
- **Viewers:** Markdown, PDF and plain text. Other types (for example Word, or images as documents) can be downloaded, or shown by a viewer from another package. Viewer manifests do not support conditions.
- **Localization:** English and Dutch.

## Compatibility

| Umbraco | Status |
|---|---|
| 17 | Package versions `17.x` from this branch (`main`), tested on 17.9.0 (.NET 10). The package accepts `[17.0.0, 18.0.0)`. |
| 18 | Package versions `18.x` from the `v18` branch. |
| 19 | Package versions `19.x` from the `v19` branch. |

Points to check for a newer Umbraco major:

- **Server:** the Management API attributes DocumentHub's controllers use (`BackOfficeRoute`, `MapToApi`, `JsonOptionsName`), the `BackOfficeAccess` authorization policy, `IOperationIdHandler` and the Swagger document registration, and `IComposer`/`IUmbracoBuilder`.
- **Backoffice:** the extension types `headerApp`, `modal`, `collection`, `collectionView`, `collectionTextFilter` and `repository`, and the elements and contexts DocumentHub builds on: `UmbHeaderAppButtonElement`, `UmbModalBaseElement`, `UmbCollectionDefaultElement`/`UmbDefaultCollectionContext`, `umb-table` (sorting with the `ordered` event), `UMB_INTERACTION_MEMORY_CONTEXT`, `umbHttpClient`/`tryExecute`, and the `marked` and `DOMPurify` instances the backoffice exports. In Umbraco 17 collection views are no longer routed, which is what makes the native collection work inside a modal; check that this still holds.
- **Client build:** `@umbraco-cms/backoffice` in `src/Umbraco.Community.DocumentHub.Client/package.json` must match the major; the backoffice packages are external at runtime. The Node.js version is in `src/Umbraco.Community.DocumentHub.Client/.nvmrc` (the workflows read it).

### Proof of concept validation (Umbraco 17.9.0, December 2026)

- Release notes from an Azure DevOps Git repository and local Markdown/PDF user guides were shown side by side as two tabs, with the same list, filter, sorting, viewers and document modal. Adding the second collection was configuration only.
- The document modal opens on top of the DocumentHub modal; closing it returns to the same collection, page, filter and sort order. Relative Markdown links open the linked document in another modal.
- Automated tests cover source resolution, collection isolation, path and ID validation, authorization of every endpoint, the Azure DevOps source (against a fake HTTP handler), caching, size limits, the error mapping and viewer selection. A test serves the same Markdown document from the file system and from Azure DevOps and checks that the API sees the same document.

## Branches and releases

Every Umbraco major has its own branch, and the package major follows the Umbraco major:

| Branch | Umbraco | .NET | Package versions |
|---|---|---|---|
| `main` | 17 | 10 | `17.x.y` |
| `v18` | 18 | 10 | `18.x.y` |
| `v19` | 19 | 11 | `19.x.y` |

- New work goes to `main` through a pull request and is then merged forward: `main` into `v18`, `v18` into `v19`. Only the version-specific files differ between the branches: the Umbraco ranges in `Directory.Packages.props`, the `TargetFramework` in `Directory.Build.props`, `@umbraco-cms/backoffice` in the client's `package.json` and the Node.js version in its `.nvmrc`, the example site and the compatibility notes.
- The workflows in `.github/workflows` are the same on every branch. They read the Umbraco major from the `Umbraco.Cms.Core` range and the .NET version from `TargetFramework`. `ci.yml` builds and tests every pull request and push to a release branch.
- A release is a git tag; the version is not stored in the repository. Tag a commit of the branch of that major, for example `git tag 18.0.0-beta1 origin/v18` followed by `git push origin 18.0.0-beta1`. `nuget-publish.yml` then tests, packs and publishes both packages. A tag whose major does not match the branch is refused.

## Local development

Run the Umbraco 17 example site:

```sh
dotnet run --project examples/Umbraco.Community.DocumentHub.Site.17.x/Umbraco.Community.DocumentHub.Site.17.x.csproj
```

On the first run Umbraco installs itself unattended on a local SQLite database (`umbraco/Data/Umbraco.sqlite.db`, ignored by git). Log in to the backoffice with:

| Setting  | Value             |
|----------|-------------------|
| Username | `admin@admin.com` |
| Email    | `admin@admin.com` |
| Password | `0123456789`      |

> These are local development credentials only, for the local SQLite database. They may only appear in `appsettings.Development.json` and in this README; never in `appsettings.json`, pipelines or any shared environment.

### ModelsBuilder

- Mode: `SourceCodeManual`, namespace `Umbraco.Community.DocumentHub.Site`, output folder `~/ContentTypes` (configured in `appsettings.Development.json`).
- Generate models from the backoffice (Settings > Models Builder) once document types exist. Commit the generated `ContentTypes` folder.
- After the first generation, add `@using Umbraco.Community.DocumentHub.Site` to `Views/_ViewImports.cshtml`. Adding it earlier breaks Razor compilation because the namespace does not exist yet.
