# Installation

Stagehand is installed per user from a single executable, `Stagehand-Setup-<version>.exe`, which copies itself to `%LOCALAPPDATA%\Programs\Stagehand`.

## Requirements

| Component | Requirement | Needed for |
| :--- | :--- | :--- |
| Windows | 10 or 11, x64 | Everything |
| Second display | A non-primary display; an ultra-wide one (aspect ratio above 3.5) is found automatically, and the scene canvas is 1920 x 464 | The case screen |
| L-Connect 3 | [L-Connect 3 x OpenRGB](https://lian-li.com/l-connect-3-x-openrgb/), running | Lights, fans, cooler screen and the case screen's switches |
| Secondary screen | Switched on in L-Connect 3 for the 9.2-inch screen | The case screen appearing as a Windows display |
| NVIDIA graphics card | Any card exposing NVML | GPU readings in the PC stats widget and the heat alert |
| WebView2 libraries | Embedded in the executable | The settings app |
| Spicetify with `spicetify/stagehand.js` | Installed and kept patched by the agent while **Keep Spotify patched** is on | Lyrics, Spotify's play position and Spotify controls |
| Spicy Lyrics | Optional, installed from the Spicetify Marketplace in Spotify | Word-by-word lyrics |

## Install

1. Download `Stagehand-Setup-<version>.exe` from [Releases](https://github.com/Project-Graphite/stagehand/releases).
2. Run it. The setup window installs Stagehand.
3. Choose whether to start Stagehand with Windows.

The installer copies the executable to `%LOCALAPPDATA%\Programs\Stagehand\Stagehand.exe`, creates a `Stagehand` shortcut in the Start menu, optionally creates a startup shortcut, and registers an uninstall entry under the current user. Any running installed copy is stopped first.

To install a locally built copy instead, run `./install.ps1` (see [Development](development.md)).

## Verify

1. Open **Stagehand** from the Start menu. The settings app opens and starts the background agent, which shows a tray icon.
2. Open **Settings**, then **Diagnostics**. The checks for OpenRGB, L-Connect 3, the keyboard, the microphone and Spicetify report their state, and the background agent shows as running.
3. Play something in any player Windows can see. The case screen shows its lyrics for Spotify, and its picture and title otherwise.

The header of every settings page shows `Showing on <display name>` when the case screen is found, or `No lyrics screen` when it is not.

## Update

Download the newer `Stagehand-Setup-<version>.exe` and run it. The settings app checks the GitHub releases at most once a day and shows a banner when a newer release exists; **Settings**, **About** checks on demand.

## Uninstall

Use **Installed apps** in Windows, or run:

```powershell
& "$env:LOCALAPPDATA\Programs\Stagehand\Stagehand.exe" --uninstall
```

From a source checkout, `./install.ps1 -Uninstall` runs the quiet uninstall.

Uninstalling removes the program folder, the Start menu and startup shortcuts and the uninstall entry. Settings and lighting profiles stay in `%LOCALAPPDATA%\Stagehand`.
