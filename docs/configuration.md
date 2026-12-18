# Configuration

Stagehand is configured through the settings app, which writes JSON files to `%LOCALAPPDATA%\Stagehand`; it has no environment variables.

The settings app and the agent do not call each other for configuration. The settings app writes a file, and the agent watches it with a file system watcher (150 ms debounce) and applies the change. Editing the JSON by hand while Stagehand runs has the same effect, but the settings app is the supported route.

## Data folder

| Item | Location |
| :--- | :--- |
| Data folder | `%LOCALAPPDATA%\Stagehand` |
| Program folder | `%LOCALAPPDATA%\Programs\Stagehand` |
| Start menu shortcut | `Stagehand.lnk` in the current user's Programs folder |
| Startup shortcut | `Stagehand.lnk` in the current user's Startup folder, present only when **Start with Windows** is on |

Each file in the data folder is described in [Data files](reference/data-files.md).

Writes go to a temporary file and replace the original, which is kept as `<name>.bak`. When a file cannot be read, Stagehand logs the failure and loads the `.bak` copy.

## General settings

`settings.json` holds the values below. A value missing from the file takes its default. Scenes, the shared backdrop and the device blocks are described afterwards.

### Scenes and lyrics

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `SceneMusic` | string | `music` | Scene id used while music plays |
| `SceneIdle` | string | `idle` | Scene id used when nothing plays |
| `SceneOverride` | string | empty | Scene id kept on screen; empty means automatic |
| `TransitionSeconds` | number | `0.75` | Duration of the transition between scenes |
| `LyricOffsetSeconds` | number | `0.1` | Timing offset. Raise it if lines light up late, lower it if they run early. The settings app allows -1 to 1.5 in steps of 0.05 |
| `KeepSpotifyPatched` | boolean | `true` | Install Spicetify, Marketplace and the Stagehand extension when missing, and patch Spotify again after it updates. See [Lyrics](features/lyrics.md#keeping-spotify-patched) |
| `LyricFont` | string | empty | Font family; empty uses the default |
| `LyricSize` | string | `M` | Lyric size |
| `LyricAlign` | string | `Left` | `Left` or `Center` |
| `Highlight` | string | `Lines` | `Lines` (line by line) or `Words` (word by word) |
| `HighlightColor` | string | `White` | `White` or `Cover` (taken from the cover art), or a colour |
| `LyricActiveColor` | string | empty | Colour of the active line |
| `LyricInactiveColor` | string | empty | Colour of the other lines |
| `LyricLineSpacing` | number | `1` | Line spacing multiplier |
| `LyricGlow` | number | `0` | Glow around the active line |
| `LyricAnimation` | number | `1` | Animation strength |
| `LyricVisibleLines` | integer | `5` | Number of visible lines |
| `RomanizeMode` | string | `Off` | `Off`, `Below` or `Only`, for Japanese and Korean |
| `CoverMotion` | number | `1` | Motion of the cover widget |
| `IdleAfterPauseSeconds` | integer | `20` | Seconds after pausing before the idle scene shows |

### Weather

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `WeatherCity` | string | empty | City name chosen in the settings app |
| `WeatherLatitude` | number | `0` | Latitude of the chosen city |
| `WeatherLongitude` | number | `0` | Longitude of the chosen city |
| `WeatherFahrenheit` | boolean | `false` | Show Fahrenheit instead of Celsius |

### Display and window behaviour

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Display` | string | empty | Windows device name of the case screen; empty selects an ultra-wide non-primary display |
| `KeepMouseOff` | boolean | `true` | Keep the mouse pointer off the case screen |
| `HoverControls` | boolean | `true` | Playback controls on hover; applies when `KeepMouseOff` is off |
| `KeepWindowsOff` | boolean | `true` | Move other programs' windows off the case screen |
| `ShowTrayIcon` | boolean | `true` | Show the tray icon |
| `Favourites` | string list | empty | Items pinned to the favourites menu |

### Switches, shortcuts and sleep timer

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `LightsExcluded` | string | empty | Lighting devices the lights switch leaves alone |
| `ScreensExcluded` | string | empty | Screens the screens switch leaves alone |
| `HotkeyLights` | string | empty | Global hotkey for the lights switch, such as `Ctrl+Alt+L` |
| `HotkeyScreens` | string | empty | Global hotkey for the screens switch |
| `HotkeyAllOff` | string | empty | Global hotkey that switches the lights, screens and monitors off until the next real input |
| `SleepLights` | boolean | `true` | Switch the lights off when the sleep timer ends |
| `SleepScreens` | boolean | `true` | Switch the screens off when the sleep timer ends |
| `SleepFadeSeconds` | integer | `60` | Seconds the music takes to fade out before it pauses (5 to 180 in the settings app) |

### Music sync and ambient lighting

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `MusicSync` | boolean | `false` | Sync lights to music |
| `MusicSyncMode` | string | `Spectrum` | `Spectrum` or `Pulse` |
| `MusicSyncFans` | boolean | `true` | Include the fans and cooler |
| `MusicSyncSensitivity` | number | `1` | Sensitivity |
| `MusicSyncSmoothing` | number | `0.12` | Smoothing |
| `MusicSyncBrightness` | number | `1` | Brightness cap |
| `MusicSyncColor` | string | `Default` | `Default`, `Cover`, `Profile`, `Rainbow` or a colour |
| `MusicSyncFanIntensity` | number | `1` | Fan and cooler intensity |
| `MusicSyncFanStyle` | string | `Animated` | Fan behaviour |
| `MusicSyncFanEffect` | integer | `0` | Fan effect index |
| `Ambient` | boolean | `false` | Light the case from the screen |
| `AmbientDisplay` | string | empty | Monitor sampled for ambient lighting |
| `AmbientFps` | integer | `30` | Update rate |
| `AmbientSmoothing` | number | `0.25` | Smoothing |
| `AmbientSaturation` | number | `1.3` | Saturation |
| `AmbientBrightness` | number | `1` | Brightness cap |
| `AmbientBlackBars` | boolean | `true` | Ignore black bars above and below films |

### White calibration and devices

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `CalibrateWhite` | boolean | `false` | Apply the per-device white correction |
| `CaseWhite` | list | empty | Per-device correction values |
| `WhitePreview` | string | empty | Device being previewed in the settings app |
| `MicGainDb` | number or null | `null` | Microphone gain stored in the microphone, -20 to 12 dB in the settings app |
| `MicHoldPercent` | integer | `100` | Windows microphone level to hold |
| `MicHoldDevices` | string list | empty | Microphones held at that level |
| `SilencedApps` | string list | empty | Apps kept at zero volume |
| `SilencedOutputs` | string list | empty | Outputs on which those apps are silenced |
| `MicLight` | object | see below | Microphone lighting |
| `KeyboardLight` | object | see below | Keyboard lighting |

`MicLight` and `KeyboardLight` share these fields: `Mode`, `Colour` (default `#FFFFFF`), `Brightness` (`100`), `OffWithCase` (`true`), `FollowGlitch` (`true`), `FollowMusic` (`true`), `Warmth` (`0`), `Red`, `Green` and `Blue` (`100` each). `MicLight.Mode` is `Off`, `Colour` or `Case` and defaults to `Off`. `KeyboardLight` also holds `Effect` (`1`) and `Speed` (`50`), and its `Mode` defaults to `Off`. Its `DimWhite` (default `null`) is a second set of `Warmth`, `Red`, `Green` and `Blue` for half brightness and below; `null` keeps the one correction at every brightness.

### Scenes and backdrop

`Scenes` is the list of scenes, and `Backdrop` is the shared background (`Background`, `MediaPath`, `MediaZoom`, `MediaFocusX`, `MediaFocusY`, `WallpaperFile`, `Blur`, `Brightness`, `Saturation`). A scene with `UseSharedBackground` set to `true` uses the shared backdrop. A scene's `Style` (`Default`, `Ember` or `Cyber`) and `GlassCards` set the look of its cards. See [Case screen](features/case-screen.md).

The full list of fields is in `src/App/Settings.cs`.

## Network addresses

| Address | Direction | Used for |
| :--- | :--- | :--- |
| `http://127.0.0.1:11021` | Outbound, local | L-Connect 3's service: lighting, fan and cooler screens, case screen |
| `127.0.0.1:6742` | Outbound, local | OpenRGB server: live colours |
| `http://localhost:47820` | Inbound, local | Stagehand's own listener, see [Local HTTP interface](reference/local-http.md) |
| `https://api.github.com` | Outbound | Update check (latest release of `Project-Graphite/stagehand`) |
| `geocoding-api.open-meteo.com`, `api.open-meteo.com` | Outbound | City search and forecast for the weather widget |
| `1.1.1.1` | Outbound, ICMP | Ping for the network widget, every 5 seconds while a scene shows it |

The coding agents widget only reads local files, see [Case screen](features/case-screen.md). The FPS widget starts a local event tracing session named `Stagehand frame times`.

## Command line

See [Command line](reference/command-line.md).
