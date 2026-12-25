<p align="center"><img src=".images/icon.png" width="96" alt="Stagehand"></p>

<h1 align="center">Stagehand</h1>

<p align="center">Lyrics on the screen inside a PC case, and one app for its lights, fans and screens.</p>

<p align="center">
  <img src=".images/case-screen.png" width="900" alt="The case screen with the cover art, large lyrics with the current words lit up, and a now-playing panel">
</p>

**This is Amr's app.** I built it for my own PC, a Lian Li case with the 9.2-inch screen, wireless fans and L-Connect 3,
and it does things the way I use them.

There's a little screen built into my case. I went through the options it came with and kept thinking that I had a whole
screen sitting right there, so why couldn't it show the words to whatever I'm listening to? Now it does, word by word.
The day after that worked, it was running the lights too, and it has kept growing since.

While I was learning how to talk to that screen, I froze it so badly that only switching off the power supply brought it
back. Twice. Stagehand uses the device's own commands now.

<p align="center">
  <img src=".images/case-stats.webp" width="900" alt="The same screen showing the time and the processor, graphics card and memory, with a line of lyrics underneath">
</p>

You're welcome to take it and change whatever you like. It isn't a general product, though: the defaults follow my
hardware, and even the white is calibrated for my particular lights. Every part is explained in
[the docs](docs/README.md), and there's more about it on
[project-graphite.com/stagehand](https://project-graphite.com/stagehand).

## What it does

- Word-by-word lyrics for Spotify on the case screen, and a picture-and-title card for everything else Windows plays.
- Scenes for the case screen: lyrics, now playing, clock, PC stats, network, FPS, drives, weather or your coding agents, in three screen styles.
- Case lighting through L-Connect 3: effects, profiles, themes, music sync and calibrated white.
- Content for the fan and cooler screens, switched together with the case screen.
- Automations, such as switching the case off at night or showing stats while a game runs.

## How it works

```mermaid
flowchart LR
    M["Media source<br/>(whatever Windows plays)"] -->|title, picture and position| N[Stagehand]
    S["Spotify + Spicetify extension"] -->|lyrics and position, localhost:47820| N
    N --> C["Lyrics or media card<br/>on the case screen"]
    N -->|HTTP, localhost:11021| LC[L-Connect 3]
    N -->|OpenRGB, localhost:6742| R[Lights]
    LC --> F[Fans]
    LC --> SC[Fan and cooler screens]
```

Stagehand reads what is playing from Windows. For Spotify, the Spicetify extension in `spicetify/`
hands over the lyrics [Spicy Lyrics](https://github.com/Spikerko/spicy-lyrics) has loaded, timed
word by word, or Spotify's own lines, together with Spotify's play position. Any other player,
browser or streaming service gets a card with its picture and title. Stagehand also controls the
case lights, fans and screens through L-Connect 3 and its OpenRGB server.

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

[MIT](LICENSE). Lyrics come from Spicy Lyrics and Spotify and belong to their rights holders.
`assets/kanji-readings.gz` is derived from
[JMdict](https://www.edrdg.org/wiki/index.php/JMdict-EDICT_Dictionary_Project), the property of the
[Electronic Dictionary Research and Development Group](https://www.edrdg.org/), and is shared under
[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).
