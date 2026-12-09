# Configuration

Stagehand has no environment variables. Everything lives in `%LOCALAPPDATA%\Stagehand`. The settings app edits these files, and the agent watches them and reloads on change.

## Data files

| File or folder | What it holds |
| :--- | :--- |
| `settings.json` | General settings, listed below |
| `rules.json` | Automation rules |
| `automation-state.json` | Which rule's actions are currently applied |
| `lighting.json` | Lighting profiles, themes and the active profile |
| `switches.json` | State of the lights and screens switches, so they can be restored exactly |
| `sleep-timer.json` | The sleep timer routine |
| `nudges.json` | Per-song lyric timing nudges |
| `lyrics-status.json` | What the lyrics view is doing, read by the settings app |
| `lyrics-cache` | Lyrics cached as `.lrc` files |
| `runtime` | The UI and WebView2 libraries extracted from the executable |
| `webview` | WebView2 user data |

Writes use a temporary file and keep a `.bak` copy. If a file is unreadable, Stagehand uses its backup.

## Settings in `settings.json`

| Group | Settings |
| :--- | :--- |
| Scenes | `SceneMusic`, `SceneIdle`, `SceneOverride`, `TransitionSeconds` |
| Lyrics | `LyricOffsetSeconds`, `LyricFont`, `LyricSize`, `LyricAlign`, `Highlight`, `HighlightColor`, `LyricActiveColor`, `LyricInactiveColor`, `LyricLineSpacing`, `LyricGlow`, `LyricAnimation`, `LyricVisibleLines`, `RomanizeMode`, `CoverMotion` |
| Display | `Display`, `KeepMouseOff`, `KeepWindowsOff`, `HoverControls`, `IdleAfterPauseSeconds`, `ShowTrayIcon` |
| Switches | `LightsExcluded`, `ScreensExcluded`, `HotkeyLights`, `HotkeyScreens`, `SleepLights`, `SleepScreens`, `SleepFadeSeconds` |
| Music sync | `MusicSync`, `MusicSyncMode`, `MusicSyncFans`, `MusicSyncSensitivity`, `MusicSyncSmoothing`, `MusicSyncBrightness`, `MusicSyncColor`, `MusicSyncFanIntensity`, `MusicSyncFanStyle`, `MusicSyncFanEffect` |
| White and devices | `CalibrateWhite`, `WhitePreview`, `MicHoldPercent` |
| Weather | `WeatherCity`, `WeatherLatitude`, `WeatherLongitude`, `WeatherFahrenheit` |

The full list is in `src/App/Settings.cs`.

## Network

| Address | Used for |
| :--- | :--- |
| `https://lrclib.net` | Lyrics lookup and search |
| `127.0.0.1:11021` | L-Connect 3's local service: lighting, fan and cooler screens, case screen |
| `127.0.0.1:6742` | OpenRGB server: live colours |
| `localhost:47820` | Stagehand's own listener, used by the Spicetify extension and the settings app's Spotify controls |
| Open-Meteo | City search and forecast for the weather widget |

## Command line

| Argument | Effect |
| :--- | :--- |
| none | Open the settings app and start the agent |
| `--agent` | Run the agent only |
| `--install` | Install this copy, with `--startup` to start with Windows |
| `--uninstall` | Remove Stagehand, with `--quiet` to skip the prompt |
