#!/usr/bin/env bash
# Reads the supported Umbraco major and the .NET SDK version from the repository, so the workflows are the same on
# every release branch (main, v18, v19, ...). Writes umbraco-major and dotnet-version to $GITHUB_OUTPUT.
set -euo pipefail

major=$(sed -nE 's#.*<PackageVersion Include="Umbraco\.Cms\.Core" Version="\[([0-9]+)\.0\.0, *[0-9.]+\)".*#\1#p' Directory.Packages.props)
framework=$(sed -nE 's#.*<TargetFramework>net([0-9]+\.[0-9]+)</TargetFramework>.*#\1#p' Directory.Build.props)

if [[ -z "$major" ]]; then
  echo "::error::Could not read the Umbraco.Cms.Core range ([N.0.0, M.0.0)) from Directory.Packages.props."
  exit 1
fi
if [[ -z "$framework" ]]; then
  echo "::error::Could not read the TargetFramework (netX.Y) from Directory.Build.props."
  exit 1
fi

echo "Umbraco $major, .NET $framework"
echo "umbraco-major=$major" >> "$GITHUB_OUTPUT"
echo "dotnet-version=$framework.x" >> "$GITHUB_OUTPUT"
