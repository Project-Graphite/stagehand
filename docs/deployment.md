# Deployment

Stagehand is a desktop application with no server component; deployment means publishing a release of the Windows executable.

## Release

Pushing a tag that matches `v*` runs `.github/workflows/release.yml`, which calls the organisation's reusable release workflow (`Project-Graphite/actions`, `reusable-release.yml`).

| Item | Value |
| :--- | :--- |
| Trigger | A pushed tag matching `v*` |
| Runner | `windows-2025` |
| Build | `./build.ps1 -Version <version without suffix>` |
| Artefact | `bin/Stagehand-Setup-<version>.exe`, a copy of `bin/Stagehand.exe` |
| Published to | GitHub Releases of `Project-Graphite/stagehand` |
| Build provenance | The workflow has `attestations: write` and `id-token: write` permissions |

`Stagehand-Setup-<version>.exe` and `Stagehand.exe` are the same file. When the file name starts with `Stagehand-Setup`, it opens the setup window and installs itself.

## Runtime layout

| Item | Description |
| :--- | :--- |
| Install location | `%LOCALAPPDATA%\Programs\Stagehand\Stagehand.exe`, per user, no administrator rights |
| Processes | One agent (`--agent`) and, while the settings window is open, one settings app, both from the same executable |
| Listening ports | `localhost:47820` only |
| Data | `%LOCALAPPDATA%\Stagehand`, see [Data files](reference/data-files.md) |
| Updates | The settings app reads the latest GitHub release at most once a day; installing a newer `Stagehand-Setup-<version>.exe` replaces the installed copy |

## Pinned dependency

`build.ps1` downloads the WebView2 NuGet package version `1.0.4370.26` and refuses to continue unless its SHA-256 hash matches the pinned value. Its libraries are embedded in the executable.
