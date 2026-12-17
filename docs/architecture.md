# Architecture

Stagehand is one executable, `Stagehand.exe`, that runs in two roles: a background agent and a settings app.

## Components

| Component | Technology | Responsibility |
| :--- | :--- | :--- |
| Agent (`--agent`) | C#, WPF, Windows Forms tray icon | Case screen, lights, automations, devices; holds a single-instance mutex |
| Settings app | C#, WPF window hosting WebView2 | Hosts the settings UI and answers its calls |
| Settings UI (`ui/`) | React 19, TypeScript, Vite, Tailwind CSS | The pages; talks to C# through a bridge |
| Media session | `GlobalSystemMediaTransportControlsSessionManager` | Current track, playback state and a smoothed playback clock |
| Lyrics | Parser for the lyrics the extension sends | Lines with per-syllable, per-line or no timing |
| Spicetify extension (`spicetify/stagehand.js`) | JavaScript | Spotify lyrics (from Spicy Lyrics' cache, or Spotify's own lines), play position and playback state |
| L-Connect 3 client | HTTP to `127.0.0.1:11021` | Fan and cooler screens, case screen switches, lighting state |
| OpenRGB client | TCP to `127.0.0.1:6742` | Live colours for lights |
| Devices | HID (`hid.dll`) | VIA keyboard and Fifine microphone |
| Installer | Registry, shortcuts | Per-user install, update and uninstall |

## Source layout

The C# sources are grouped by feature under `src/`: `App` (entry point, settings, installer, backup, diagnostics, updates, recovery), `Audio`, `Automations`, `CaseScreen`, `Devices`, `FanScreens`, `Lighting` and `Lyrics`. The UI under `ui/src` is grouped into `modules` per settings page, with `app` and `shared` alongside.

## The agent

Started with `--agent`. It owns:

- **Now playing** (`src/Audio/NowPlaying.cs`): the Windows media session.
- **Lyrics** (`src/Lyrics/`): the lyrics parser, romanisation, the listener for the Spicetify extension, and the upkeep that installs Spicetify and patches Spotify again after updates.
- **Case screen** (`src/CaseScreen/`): a WPF window placed on the case display, drawing the active scene, with the wallpaper, weather, hardware and visualizer sources.
- **Lighting** (`src/Lighting/`): the lighting loop, music sync, ambient lighting, the Glitch effect, live preview and white correction.
- **Switches and fan screens** (`src/Devices/CaseSwitches.cs`, `src/FanScreens/`).
- **Automations** (`src/Automations/`): rules, routines, game detection.
- **Devices** (`src/Devices/`, `src/Audio/`): keyboard, microphone, keymaps, app volume and the volume guard.
- **Recovery** (`src/App/Recovery.cs`): reconnects devices after resume, device arrival and L-Connect 3 returning.

## The settings app

Started without arguments. The page in `ui/` is built into `ui.zip`, embedded in the executable and extracted to `%LOCALAPPDATA%\Stagehand\runtime` on the first run of each build. The page calls C# through a bridge (`ui/src/shared/bridge/bridge.ts`); a mock (`ui/src/shared/bridge/mock.ts`) lets the page run in a browser without the host.

## Data flow

```mermaid
flowchart LR
    M["Windows media session"] -->|track, position| A[Agent]
    S["Spotify + Spicetify extension"] -->|lyrics and position, localhost:47820| A
    A --> C["Case screen window"]
    A -->|HTTP, 127.0.0.1:11021| LC[L-Connect 3]
    A -->|OpenRGB, 127.0.0.1:6742| R[Lights]
    A -->|HID| D["Keyboard, microphone"]
    UI[Settings app] -->|writes JSON files| F[(Data folder)]
    F -->|file watcher| A
    UI -.->|localhost:47820| A
```

The settings app and the agent do not call each other for configuration. The settings app writes JSON files and the agent reloads them when they change. The settings app calls the agent's listener on port 47820 only for Spotify controls and live previews.

## Storage

All state is JSON files and a lyrics cache in `%LOCALAPPDATA%\Stagehand`, see [Data files](reference/data-files.md). There is no database and no network service of Stagehand's own beyond the local listener.

## Switching off and restoring

`CaseSwitches` records what it is about to change in `switches.json`, applies the change and restores it on request. Lights are switched off by posting a static black effect over L-Connect 3's lighting, and restored from a snapshot. Screens record the cooler screen state, each fan screen's brightness and the case screen's brightness or backlight, and are re-applied every 30 seconds while switched off.

## Process lifecycle

| Mechanism | Name | Purpose |
| :--- | :--- | :--- |
| Mutex | `Stagehand.Agent` | Only one agent runs |
| Mutex | `Stagehand.App` | Only one settings app runs |
| Event | `Stagehand.ShowSettings` | Activates the existing settings window |
| Event | `Stagehand.Quit` | Asks the agent to exit (tray `Quit`, installer) |

The agent registers with Windows application restart. On exit it stops automations, devices, music sync, ambient and Glitch lighting, restores the lighting and fades the case screen out.
