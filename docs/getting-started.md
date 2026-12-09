# Getting started

## What you need

- Windows 10 or 11.
- A second display. Stagehand looks for the case screen among Windows' displays (1920 x 464). In L-Connect 3, turn on **Secondary screen** for the 9.2-inch screen.
- For lights and screen switches: [L-Connect 3 x OpenRGB](https://lian-li.com/l-connect-3-x-openrgb/) running.
- For GPU tiles and heat alerts: an NVIDIA graphics card, because the readings come from NVML.

## Install

1. Download `Stagehand-Setup-<version>.exe` from [Releases](https://github.com/Project-Graphite/stagehand/releases).
2. Run it. The setup copies Stagehand to `%LOCALAPPDATA%\Programs\Stagehand`, adds a Start menu entry and offers to start it with Windows.

Installing over Graphite Lyrics removes the old app and carries its settings, switch state and lyrics cache over.

## First run

Open **Stagehand** from the Start menu. This starts the settings app and, if it is not already running, the background agent in the tray. Play a song in any player Windows can see and the case screen shows its lyrics.

To remove it, use **Installed apps** in Windows or `Stagehand.exe --uninstall`. Your settings and cached lyrics stay in `%LOCALAPPDATA%\Stagehand`.

See [Using Stagehand](usage.md) for what to do next.
