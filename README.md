# Stagehand

**This is Amr's app.** It's built for Amr's own PC, a Lian Li case with the 9.2-inch screen,
wireless fans and L-Connect 3, and it does things the way Amr uses them. Defaults, device handling
and tuning such as the white calibration are set for that hardware.

It's open source, so if you like it, take it and adjust it to your own needs. It isn't a general
product, though: what it does and how it changes follows Amr's use cases.

![Lyrics on the case screen](.images/case-screen.png)

## What it does

- Time-synced lyrics for whatever Windows is playing, shown on the case screen.
- Scenes for the case screen: lyrics, now playing, clock, PC stats or weather.
- Case lighting through L-Connect 3: effects, profiles, themes, music sync and calibrated white.
- Content for the fan and cooler screens, switched together with the case screen.
- Automations, such as switching the case off at night or showing stats while a game runs.

## How it works

```mermaid
flowchart LR
    M["Music source<br/>(whatever Windows plays)"] -->|track and position| N[Stagehand]
    S["Spotify + Spicetify extension"] -.->|synced lines, localhost:47820| N
    L[LRCLIB] -->|time-synced lyrics| N
    N --> C["Lyrics scene<br/>on the case screen"]
    N -->|HTTP, localhost:11021| LC[L-Connect 3]
    N -->|OpenRGB, localhost:6742| R[Lights]
    LC --> F[Fans]
    LC --> SC[Fan and cooler screens]
```

Stagehand reads the current track from Windows, fetches time-synced lyrics from LRCLIB (or takes
them from Spotify through the optional Spicetify extension in `spicetify/`) and draws them on the
case screen. It controls the case lights, fans and screens through L-Connect 3 and its OpenRGB
server.

## Use it

Download `Stagehand-Setup-<version>.exe` from
[Releases](https://github.com/Project-Graphite/stagehand/releases) and run it. It needs Windows 10
or 11 and a second display. Case control also needs
[L-Connect 3 x OpenRGB](https://lian-li.com/l-connect-3-x-openrgb/) running. Settings live in
`%LOCALAPPDATA%\Stagehand`.

## Build

Needs Visual Studio Build Tools with MSBuild, a Windows 10 or 11 SDK and Node.js.

```powershell
./build.ps1      # builds bin\Stagehand.exe
./install.ps1    # builds and installs this copy
```

## License

[MIT](LICENSE). Lyrics come from [LRCLIB](https://lrclib.net) and belong to their rights holders.
`assets/kanji-readings.gz` is derived from
[JMdict](https://www.edrdg.org/wiki/index.php/JMdict-EDICT_Dictionary_Project), the property of the
[Electronic Dictionary Research and Development Group](https://www.edrdg.org/), and is shared under
[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).
