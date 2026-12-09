# Development

Stagehand is built with a PowerShell script that calls the Roslyn compiler directly; there is no solution or project file.

## Requirements

| Component | Version |
| :--- | :--- |
| Windows | 10 or 11, x64 |
| Visual Studio Build Tools | With the MSBuild component, which provides the Roslyn `csc.exe` |
| Windows SDK | A Windows 10 or 11 SDK (for `Windows.winmd`) |
| Node.js | For the settings UI |
| PowerShell | `powershell.exe` 5.1 or later |

## Repository layout

| Path | Purpose |
| :--- | :--- |
| `src/App/` | Entry point, installer, settings, backup, diagnostics, update check, recovery, the settings window host |
| `src/Audio/` | Now playing, audio spectrum, app volume, Spotify remote |
| `src/Automations/` | Rules, routines, game detection |
| `src/CaseScreen/` | The case screen window, scenes, wallpaper, weather, meters, visualizer |
| `src/Devices/` | Case switches, HID, keyboard, keymaps, microphone and its lighting, display backlight |
| `src/FanScreens/` | Fan and cooler screens |
| `src/Lighting/` | Lighting loop, profiles, music sync, ambient, Glitch, live preview |
| `src/Lyrics/` | LRCLIB client, Spotify lyrics listener, romanisation |
| `ui/` | The React settings UI (`app`, `modules`, `shared`) |
| `tests/` | Test harness and specs, run by `tests/run.ps1` |
| `assets/` | The app icon and the kanji readings, derived from JMdict (CC BY-SA 4.0) |
| `spicetify/` | The optional Spotify extension |
| `tools/` | `build-kanji-readings.ps1` |
| `build.ps1`, `install.ps1` | Build and install scripts |
| `.github/workflows/` | `quality.yml` and `release.yml` |

## Commands

| Command | Description |
| :--- | :--- |
| `./build.ps1` | Builds `bin\Stagehand.exe` |
| `./install.ps1` | Builds and installs this copy |
| `./tests/run.ps1` | Compiles the tests with the sources and runs them |
| `cd ui; npm ci` | Installs the UI dependencies |
| `cd ui; npm run dev` | Runs the UI with Vite; with no WebView2 host attached it uses the mock in `ui/src/shared/bridge/mock.ts` |
| `cd ui; npm run build` | Type-checks (`tsc -b`) and builds the UI |

## What the build does

1. Stamps the version from the latest `vX.Y.Z` tag (or `-Version`) into `obj\Version.g.cs`.
2. Runs `npm ci` and `npm run build` in `ui/`, then zips `ui/dist` into `obj\ui.zip`.
3. Downloads the WebView2 NuGet package pinned by version and SHA-256 hash and extracts its libraries.
4. Finds `csc.exe` and the Windows SDK metadata, and compiles every `.cs` file under `src/` with warnings as errors, together with the icon, the kanji dictionary and the embedded UI.

## Tests and CI

`tests/` holds `AmbientTests.cs`, `ColourTests.cs` and `OpenRgbTests.cs` on a small harness (`Harness.cs`); `tests/run.ps1` compiles them with the sources and runs the result.

`.github/workflows/quality.yml` runs on every pull request and every push to `main`, on `windows-2025`:

| Step | Command |
| :--- | :--- |
| Build | `./build.ps1` |
| Test | `./tests/run.ps1` |

## UI conventions

The UI uses React 19, TypeScript, Vite and Tailwind CSS. Each settings page is a module in `ui/src/modules/<page>` with its own `components`, `pages` and `utils`, exported through an `index.ts`; code shared by modules is in `ui/src/shared`.
