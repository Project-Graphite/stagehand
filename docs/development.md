# Development

## Requirements

- Windows 10 or 11 and a Windows SDK.
- Visual Studio Build Tools with the MSBuild component, which provides the Roslyn `csc.exe`.
- Node.js for the settings UI.

## Build

```powershell
./build.ps1      # builds bin\Stagehand.exe
./install.ps1    # builds and installs this copy
```

`build.ps1` has no project file behind it. It:

1. Stamps the version from the latest `vX.Y.Z` tag (or `-Version`) into `obj\Version.g.cs`.
2. Runs `npm ci` and `npm run build` in `ui/`, then zips `ui/dist` into `obj\ui.zip`.
3. Downloads the WebView2 NuGet package pinned by version and SHA-256 hash and extracts its libraries.
4. Finds `csc.exe` and the Windows SDK metadata, and compiles every file in `src/` together with the icon, the kanji dictionary and the embedded UI.

CI (`.github/workflows/quality.yml`) runs `./build.ps1` on every pull request and push to `main`. Pushing a `v*` tag runs the release workflow, which publishes `Stagehand-Setup-<version>.exe`.

## UI

```powershell
cd ui
npm ci
npm run dev
```

The UI uses React 19, TypeScript, Vite and Tailwind CSS. Under `npm run dev`, with no WebView2 host attached, it uses the mock in `ui/src/shared/bridge/mock.ts`.

## Layout

| Path | What it is |
| :--- | :--- |
| `src/` | The C# agent and settings host |
| `ui/` | The React settings UI |
| `assets/` | The app icon and the Japanese kanji readings, derived from JMdict (CC BY-SA 4.0) |
| `spicetify/` | The optional Spotify extension |
| `tools/` | Script that builds the kanji readings |
| `build.ps1`, `install.ps1` | Build and install |

The code is MIT licensed. Lyrics come from LRCLIB and belong to their rights holders.
