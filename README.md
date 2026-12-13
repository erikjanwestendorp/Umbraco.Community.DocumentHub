# Umbraco.Community.DocumentHub
An extensible document hub for the Umbraco Backoffice. Bring release notes, user guides and documentation into Umbraco, regardless of their source or file format.

## Repository structure

```text
Umbraco.Community.DocumentHub.slnx
Directory.Build.props        Shared build settings (net10.0, nullable, implicit usings)
Directory.Packages.props     Central package versions (Umbraco.* as a major range)
src/
  Umbraco.Community.DocumentHub/              The NuGet package
tests/
  Umbraco.Community.DocumentHub.Tests/        NUnit tests
examples/
  Umbraco.Community.DocumentHub.Site.17.x/    Umbraco 17 example site
pipelines/
  publish.yml                                 Publish pipeline (placeholder)
```

There is one example site per supported Umbraco major (`Site.17.x`, later `Site.18.x` and `Site.19.x`). Each example site references the local package project and pins its own exact Umbraco version in `examples/<site>/Directory.Packages.props`.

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
