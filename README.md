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
- Looks for the fan and cooler screens.
- Automations, such as switching the case off at night or showing stats while a game runs.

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
