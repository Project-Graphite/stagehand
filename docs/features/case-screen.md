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
| `network` | Network |
| `weather` | Weather |
| `agents` | Coding agents |
| `fps` | FPS |
| `drives` | Drives |

Widget options include clock 12 or 24-hour display, seconds and date style; which PC stats tiles show (CPU, GPU, VRAM, RAM); which network figures show (download, upload, ping); cover radius, shadow, title and artist; and which song details show (progress, album, track number); weather condition, range and the next four hours; which coding agents show (Claude Code, Codex); whether FPS shows the lows, frame time and a graph; and whether drives show read and write speed.

PC stats (`PcHistory`) and network (`NetworkHistory`) draw the last minute of each figure as a graph in place of the bar, on by default; the graph fills from the right as readings arrive. PC load and memory graphs run from 0 to 100%; network graphs scale to their own highest reading. The network widget shows tiles when its box is at least 1.8 times wider than tall, and a panel otherwise.

The boxed widgets (song details, PC stats, network, FPS, drives, coding agents and the clock tile) are drawn for reading from a distance: the smallest text is 18 units of the 464-unit canvas height and the main figure is 44 to 96. Each one shrinks to fit its box and never grows past its natural size, so give it a tall box to show it at full size.

PC stats read CPU and RAM from Windows and GPU load, temperature, power and VRAM through NVML, so GPU tiles need an NVIDIA card. Network reads download and upload once a second from the adapters that have a default gateway, which leaves out virtual adapters such as WSL's, and pings `1.1.1.1` every 5 seconds while a scene shows it; the ping shows the share of the last 12 pings that got no reply as packet loss. The weather widget uses Open-Meteo with the city chosen in the settings app; the hourly row shows the next four hours in the scene's clock format.

The coding agents widget lists up to three Claude Code and Codex sessions that were active in the last 30 minutes, newest first. Each row shows the session title (Claude Code's own title, otherwise the project folder), the agent, **Working** or **Your turn**, and how long that has lasted. It reads the session files in `%USERPROFILE%\.claude\projects` and `%USERPROFILE%\.codex\sessions` every 5 seconds while a scene shows it, needs no setup in either tool, and sends nothing anywhere. A session whose last turn ended, or was interrupted, counts as waiting for you. The `agentWorking` and `agentWaiting` [automation](automations.md) triggers use the same reading, so a coding scene can come up by itself.

The FPS widget measures the app in front: frames per second and frame time over the last second, and the 1% and 0.1% lows as the 99th and 99.9th percentile frame times of the last 30 seconds, shown as frames per second. It reads DirectX 9 to 12 present events from Windows' event tracing (the `Microsoft-Windows-DXGI` and `Microsoft-Windows-D3D9` providers), in a session named `Stagehand frame times` that runs only while a scene shows the widget. Vulkan and OpenGL games count only when their driver presents through DirectX. Windows lets only administrators and members of **Performance Log Users** start that session, so the widget reads **needs permission** until **Allow FPS measuring** in the module's options adds you to that group, after an administrator prompt; sign out and back in for it to apply.

The drives widget shows how full each fixed drive is, up to four, red above 90%, and the read and write speed across all physical disks as graphs.
### Screen styles and cards

A scene's `Style` sets the look of every card and adds a backdrop between the dimming and the widgets:

| Style | Cards | Backdrop |
| :--- | :--- | :--- |
| `Default` | Light glass, rounded | None |
| `Ember` | Warm orange glass, rounded | A warm glow along the bottom and drifting embers |
| `Cyber` | Dark violet glass, square corners and a magenta-to-cyan edge | A neon horizon and a moving perspective grid |

`GlassCards` puts the clock (outside its tile) and the weather on cards like the other widgets; it is off by default. The backdrops animate only while the scene shows and the screen is on. Screen styles and the coding agents widget follow ideas from [EmberDeck](https://github.com/morty8170/EmberDeck) (MIT, EmberDeck Contributors); no code was copied.
## Backgrounds

| Type | Label | Description |
| :--- | :--- | :--- |
| `Cover` | Album cover | Cover art of the current track |
| `Media` | Image or video | A file chosen in the settings app, with zoom and focus |
| `Wallpaper` | Wallpaper Engine | A Wallpaper Engine project set on the case screen only; the earlier wallpaper is restored afterwards. Wallpaper Engine must be running |
| `Plain` | Plain | A dark gradient |

Blur, brightness and saturation apply to every type. The shared backdrop is used by every scene whose `UseSharedBackground` is on; other scenes carry their own background. A scene also has a scrim, a visualizer (`Off`, `Bars`, `Mirror`, `Wave` or `Ribbon`), dimming and an accent colour.

## Media card

In a scene with the lyrics widget, anything without lyrics replaces the scene's widgets with a media card: the picture, the source, the title, the artist or channel, and a progress bar when the source reports a duration. That covers browsers, streaming services, video players and any other app, and Spotify items without lyrics. The picture keeps its own shape, from a 2:3 poster to a 16:9 frame; a source that sends no picture shows a play mark in its place. See [Lyrics](lyrics.md) for when lyrics show.

## Limits

- Stagehand does not create the case screen as a Windows display; **Secondary screen** must be on in L-Connect 3.
- Wallpaper Engine backgrounds depend on the Wallpaper Engine installation being found and running.
