# Architecture

Stagehand is one executable, `Stagehand.exe`, that runs in two roles.

## The agent

Started with `--agent`. It holds a named mutex so only one runs, and it shows a tray icon. The agent owns:

- **Now playing** (`NowPlaying.cs`): the Windows media session, through `GlobalSystemMediaTransportControlsSessionManager`, with a smoothed playback clock.
- **Lyrics** (`Lyrics.cs`, `SpotifyLyrics.cs`): the LRCLIB client, the LRC parser with per-word timing, the on-disk cache, and the optional listener for the Spicetify extension.
- **Case screen** (`LyricsWindow.cs`, `Scenes.cs`, `ScreenPlacement.cs`): a WPF window placed on the 1920 x 464 display, drawing the active scene.
- **Lights** (`CaseSwitches.cs`, `Lighting.cs`, `LightLoop.cs`, `MusicSync.cs`, `GlitchLights.cs`): the L-Connect 3 client, the OpenRGB client, music sync and the Glitch effect.
- **Automations** (`Rules.cs`, `Automations.cs`, `Gaming.cs`): rules evaluated each second against the sampled state of the PC.
- **Devices** (`Keyboard.cs`, `Microphone.cs`, `AppVolume.cs`, `VolumeGuard.cs`): keyboard lighting and keymap over VIA, microphone levels and lighting, app volume.

## The settings app

Started without arguments. It is a WPF window (`SettingsWindow.cs`) that hosts a React page in WebView2. The page lives in `ui/` and is built into `ui.zip`, which is embedded in the executable and extracted to `%LOCALAPPDATA%\Stagehand\runtime` on first run of each build. The page talks to C# through a bridge (`ui/src/shared/bridge/bridge.ts`); a mock (`ui/src/shared/bridge/mock.ts`) lets the page run on its own.

The two roles do not call each other directly. The settings app writes JSON files, and the agent watches them with `FileSystemWatcher` and applies changes. For Spotify controls the settings app also calls the agent's local HTTP listener on port 47820.

## Switching off and restoring

`CaseSwitches` records what it is about to change, saves that to `switches.json`, applies the change and restores it on request. Lights are switched off by posting a static black effect over L-Connect 3's lighting and restored from a snapshot. Screens record the cooler screen state, each fan screen's brightness and the case screen's brightness or backlight, and are re-applied every 30 seconds while switched off.

## Install and update

`Installer.cs` installs to `%LOCALAPPDATA%\Programs\Stagehand`, creates the Start menu shortcut and an optional startup shortcut, and registers an uninstall entry under the current user. A copy named `Stagehand-Setup*` opens the setup window instead of the app. Releases are built in CI from a `v*` tag by the organisation's release workflow.
