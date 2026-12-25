# Stagehand

Stagehand is a Windows tray application that runs a Lian Li case: time-synced lyrics for Spotify, or a title card for everything else, on the 9.2-inch case screen, plus switches and automations for the case's RGB lights and screens.

It is built for one specific rig (a Lian Li case with the 9.2-inch screen, wireless fans and L-Connect 3), and defaults, device handling and the white calibration are set for that hardware. The source is open for adaptation.

![Lyrics on the case screen](../.images/case-screen.png)

## Capabilities

- Word-by-word lyrics for Spotify, taken from Spicy Lyrics through a Spicetify extension, and a picture-and-title card for everything else Windows plays.
- Scenes for the case screen: lyrics, now playing, clock, PC stats, network, FPS, drives, weather and coding agents, in three screen styles.
- Case lighting through L-Connect 3 and OpenRGB: profiles, themes, music sync, ambient lighting from the screen and calibrated white.
- One switch for RGB lights and one for screens, each restoring the earlier state when switched back on, with global hotkeys, a sleep timer and an everything-off hotkey that also turns off the monitors.
- Content and looks for the fan and cooler screens.
- Automations that react to time, games, programs, music, idle time, GPU temperature and the lock screen.
- Keyboard lighting, keymaps and macros over VIA, and microphone gain, level and lighting.
- Backup and restore, diagnostics and an update check in the settings app.

## At a glance

| Item | Value |
| :--- | :--- |
| Platform | Windows 10 or 11 (x64) |
| Stack | C# (WPF, built with `csc.exe`, no project file), React 19 and TypeScript in WebView2 |
| Licence | MIT |
| Hardware | Lian Li case with a 9.2-inch screen, controlled through L-Connect 3 x OpenRGB |
| Status | Released as `Stagehand-Setup-<version>.exe` on GitHub |
| Source | [github.com/Project-Graphite/stagehand](https://github.com/Project-Graphite/stagehand) |

## Documentation

- [Installation](installation.md): requirements, install, verification, update and uninstall.
- [Configuration](configuration.md): data files, settings, network addresses and the command line.
- [Features](features/README.md): what each part of Stagehand does.
  - [Lyrics](features/lyrics.md): sources, matching, timing and romanisation.
  - [Case screen](features/case-screen.md): scenes, layouts, backgrounds and modules.
  - [Lighting](features/lighting.md): profiles, themes, music sync, ambient lighting and white correction.
  - [Case switches](features/switches.md): the lights and screens switches, hotkeys, everything off and the sleep timer.
  - [Fans and cooler](features/fans-and-cooler.md): fan and cooler screens.
  - [Automations](features/automations.md): rules, triggers and actions.
  - [Devices](features/devices.md): keyboard, microphone and app volume.
  - [Settings app](features/settings-app.md): pages, undo, backup, diagnostics and updates.
- [Architecture](architecture.md): the agent, the settings app and how they reach the hardware.
- [Reference](reference/README.md): command line, local HTTP interface and data files.
  - [Command line](reference/command-line.md): arguments and build scripts.
  - [Local HTTP interface](reference/local-http.md): the agent's listener on port 47820.
  - [Data files](reference/data-files.md): every file in the data folder.
- [Deployment](deployment.md): how releases are built and published.
- [Development](development.md): repository layout, commands and CI checks.
- [Troubleshooting](troubleshooting.md): symptoms, causes and resolutions.
