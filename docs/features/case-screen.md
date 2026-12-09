# Case screen

The case screen is the 9.2-inch display on which Stagehand draws the active scene, a 1920 x 464 canvas.

## Screen selection

The agent looks for a non-primary Windows display. The display named in `Display` is used when present; otherwise the first non-primary display with an aspect ratio above 3.5 is used. If none is found the window is hidden and the settings header shows `No lyrics screen`. The window is re-placed when display settings change.

The window is topmost and takes no focus. The following guards run while the agent is up:

- `KeepMouseOff` keeps the pointer off the screen.
- `KeepWindowsOff` moves other programs' windows to the main screen when they land on the case screen.

## Scenes

A scene is a layout, a background and a set of widgets. Stagehand shows one scene at a time.

| Selection | Setting | Description |
| :--- | :--- | :--- |
| Music | `SceneMusic` | Scene while music plays |
| Idle | `SceneIdle` | Scene when nothing plays, after `IdleAfterPauseSeconds` |
| Override | `SceneOverride` | A scene kept on screen until set back to **Automatic** |
| Automation | Rule action `scene` | A scene chosen by a [rule](automations.md) while it holds |

The default scenes are `music` (Music), `idle` (Idle), `game` (Gaming), `clock` (Big clock) and `clock-stats` (Clock and stats). `TransitionSeconds` sets the transition between scenes.

### Layouts

| Layout id | Name |
| :--- | :--- |
| `Lyrics` | Lyrics |
| `LyricsSide` | Lyrics and side panel |
| `NowPlaying` | Now playing |
| `BigClock` | Big clock |
| `ClockStats` | Clock and stats |
| `StatsHud` | Stats HUD |
| `BackgroundOnly` | Background only |
| `Custom` | Widgets placed freely on the canvas |

### Widgets

| Id | Name |
| :--- | :--- |
| `lyrics` | Lyrics |
| `cover` | Cover art and title |
| `details` | Song details |
| `songline` | Song and current line |
| `clock` | Clock and date |
| `pc` | PC stats |
| `weather` | Weather |

Widget options include clock 12 or 24-hour display, seconds and date style; which PC stats tiles show (CPU, GPU, VRAM, RAM); cover radius, shadow, title and artist; and which song details show (progress, album, track number); weather condition and range.

PC stats read CPU and RAM from Windows and GPU load, temperature, power and VRAM through NVML, so GPU tiles need an NVIDIA card. The weather widget uses Open-Meteo with the city chosen in the settings app.

## Backgrounds

| Type | Label | Description |
| :--- | :--- | :--- |
| `Cover` | Album cover | Cover art of the current track |
| `Media` | Image or video | A file chosen in the settings app, with zoom and focus |
| `Wallpaper` | Wallpaper Engine | A Wallpaper Engine project set on the case screen only; the earlier wallpaper is restored afterwards. Wallpaper Engine must be running |
| `Plain` | Plain | A dark gradient |

Blur, brightness and saturation apply to every type. The shared backdrop is used by every scene whose `UseSharedBackground` is on; other scenes carry their own background. A scene also has a scrim, a visualizer (`Off`, `Bars`, `Mirror`, `Wave` or `Ribbon`), dimming and an accent colour.

## Now-watching card

While a video plays and lyrics are loading or not found, the lyrics widget shows a now-watching card in place of lyrics. A video for which lyrics are found shows them.

## Limits

- Stagehand does not create the case screen as a Windows display; **Secondary screen** must be on in L-Connect 3.
- Wallpaper Engine backgrounds depend on the Wallpaper Engine installation being found and running.
