# Stagehand

Stagehand runs a Lian Li case from backstage. It shows time-synced lyrics for whatever Windows is
playing on the 9.2-inch case screen, or any second display, and controls the case lights and screens
from one window.

![Word-by-word lyrics on the case screen](.images/case-screen.png)

![PC stats scene on the case screen](.images/case-stats.png)

![How Stagehand works](.images/how-it-works.svg)

## What it does

- **Lyrics on the case screen.** Line or word timing, with romanized Japanese and Korean. Videos get
  their cover and title instead.
- **Scenes.** Pick what the screen shows while music plays, while nothing plays and while you game:
  lyrics, now playing, clock, PC stats or weather. Lay out each scene yourself, tune every widget, and
  share one background across scenes: the album cover, your own image or video, or a Wallpaper Engine
  wallpaper.
- **Lighting.** Every OpenRGB effect L-Connect offers, with colours, speed, brightness and direction,
  per device or as one strip. Save colour profiles with per-device RGB correction, and themes that
  pair a profile with the case screen's look.
- **Music sync.** The case lights follow the music, in the song cover's colours or your own profile;
  the fans and cooler switch effects with the music's energy.
- **Fan and cooler screens.** Templates, your own pictures or videos, brightness and rotation for
  LCD fans and the cooler screen, through L-Connect.
- **Automations.** Rules like "while a game runs, show the stats scene and turn the lights red" or
  "from 1:00 to 9:00, switch the case off".
- **Music control.** Seek, shuffle, repeat and app volume for whatever plays, plus up next and
  likes for Spotify through the Spicetify extension.
- **Favourites.** Right-click any setting, scene or profile to keep it on the Home page.
- **A clean screen.** Windows and the mouse are kept off the case screen, and switching it off turns
  it fully black instead of swapping modes.

| Scenes | Lighting |
| --- | --- |
| ![Screen page](.images/app-screen.png) | ![Lights page](.images/app-lights.png) |

## Install

1. Download `Stagehand-Setup-<version>.exe` from
   [Releases](https://github.com/Project-Graphite/stagehand/releases) and run it. No administrator
   rights are needed.
2. Open **Stagehand** from the Start menu and play something in any app that shows up in the
   Windows media controls.

It needs Windows 10 or 11 and a second display; ultra-wide case screens are found automatically.
Case control needs [L-Connect 3 x OpenRGB](https://lian-li.com/l-connect-3-x-openrgb/) running, and
RGB RAM also needs the PawnIO driver from L-Connect's `OpenRGB` folder. Settings and cached lyrics
live in `%LOCALAPPDATA%\Stagehand`.

## Build

Needs Visual Studio Build Tools with MSBuild, a Windows 10 or 11 SDK and Node.js.

```powershell
./build.ps1      # builds bin\Stagehand.exe
./install.ps1    # builds and installs this copy
```

Pushing a `v*` tag runs the Release workflow, which builds the setup and attaches it to the release.

## License

[MIT](LICENSE). Lyrics come from [LRCLIB](https://lrclib.net) and belong to their rights holders.
`assets/kanji-readings.gz` is derived from
[JMdict](https://www.edrdg.org/wiki/index.php/JMdict-EDICT_Dictionary_Project), the property of the
[Electronic Dictionary Research and Development Group](https://www.edrdg.org/), and is shared under
[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/);
`tools/build-kanji-readings.ps1` regenerates it.
