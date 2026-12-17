# Settings app

The settings app is the window in which Stagehand is configured, hosted in WebView2.

Opening `Stagehand.exe` without arguments starts the settings app and, if it is not running, the background agent. Only one settings window runs at a time; opening Stagehand again activates the existing window. Closing the window leaves the agent running.

## Pages

| Page | Contents |
| :--- | :--- |
| `Home` | Quick switches for the lights, the screens and music sync, the sleep timer, the now-playing card with per-song lyrics timing, the case screen scene picker, favourites and PC stats (CPU, GPU, VRAM, RAM) |
| `Case screen` | Tabs `Scenes`, `Background` and `Lyrics look` under the live preview, see [Case screen](case-screen.md) |
| `Lighting` | Tabs `Profiles`, `Themes`, `Music sync`, `Ambient` and `White correction`, see [Lighting](lighting.md) |
| `Fans and cooler` | See [Fans and cooler](fans-and-cooler.md) |
| `Keyboard` | See [Devices](devices.md); shown when a keyboard is found |
| `Microphone` | See [Devices](devices.md) |
| `Automations` | See [Automations](automations.md) |
| `Settings` | Tabs below |

### Settings tabs

| Tab | Contents |
| :--- | :--- |
| `General` | `Start with Windows`, `Tray icon`, the lyrics screen (display, windows and mouse, `Lyrics timing`, `Keep Spotify patched`, `Repair Spotify now`), the sleep timer's fade out and what it turns off, and `Stop Stagehand` |
| `Shortcuts` | Hotkeys for the switches and for everything off; shown when L-Connect 3 is available |
| `Backup` | Backup and restore |
| `Diagnostics` | Checks, agent state, recent errors and the log |
| `About` | Version and update check |

## Search

The search box in the header (`Ctrl+F`) finds a setting on any page by name or keyword, opens its page and tab, and highlights it.

## Undo and revert

Changes apply immediately. The undo menu in the header undoes the last change or reverts everything to the state saved when the window opened. `Ctrl+Z` undoes the last change outside text fields, and a toast with an `Undo` button appears for 6 seconds after a change.

## Favourites

A favourite pins a setting, scene, sleep duration or case switch to **Home**. Right-clicking an item, or pressing `Shift+F10` on it, opens a menu to add or remove it. Favourites are stored in `Favourites` in `settings.json`.

## Live preview

Dragging a colour or slider previews it on the hardware before it is saved; the settings app posts previews to the agent's `/preview` endpoint.

## Backup and restore

**Settings**, **Backup** backs up settings, scenes, lighting profiles and themes, automation rules and saved keymaps in one `.zip`. Restore shows what would change in each part before writing anything, and restores only the parts that are ticked. The archive layout is in [Data files](../reference/data-files.md).

## Diagnostics

**Settings**, **Diagnostics** reports the state of OpenRGB (device count), L-Connect 3, the keyboard and the microphone, whether the background agent runs (with its uptime and version), the last 20 error lines and the last 200 log lines. It can open the data folder.

## Updates

The settings app queries `https://api.github.com/repos/Project-Graphite/stagehand/releases/latest` at most once a day, caches the result in `update.json`, and shows a banner when the latest tag is newer than the running version. **Settings**, **About**, `Check for updates` forces a check. A failed check is reported as offline and does not stop the app.

## Recovery

The agent registers for restart with Windows. It reconnects devices and reapplies lighting after resume from sleep, after a HID device arrives and when L-Connect 3 comes back. If the agent exits with an error code after running for more than 10 seconds, the settings app starts it again.
