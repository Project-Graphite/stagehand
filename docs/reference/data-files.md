# Data files

The data folder `%LOCALAPPDATA%\Stagehand` holds every file Stagehand writes except the installed program.

## Files

| File or folder | Written by | Holds |
| :--- | :--- | :--- |
| `settings.json` | Settings app | General settings, scenes and the shared backdrop, see [Configuration](../configuration.md) |
| `rules.json` | Settings app | Automation rules |
| `automation-state.json` | Agent | Which rules are active and which are covered by a higher-priority rule |
| `lighting.json` | Settings app | Lighting profiles, themes and the active profile |
| `switches.json` | Agent | State of the lights and screens switches, so they can be restored exactly |
| `sleep-timer.json` | Settings app | The running sleep timer (`Until`, `Lights`, `Screens`) |
| `nudges.json` | Settings app | Per-song lyric timing nudges |
| `keymaps.json` | Settings app | Saved keyboard keymaps |
| `lyrics-status.json` | Agent | What the lyrics view is doing, read by the settings app |
| `update.json` | Settings app | Cached result of the latest release check |
| `lighting-before-stagehand.json` | Agent | Snapshot of the lighting taken before Stagehand changed it |
| `lighting-restore.json` | Agent | State used to restore lighting after a restart |
| `wallpaper-restore.json` | Agent | Wallpaper to put back after a Wallpaper Engine background |
| `log.txt`, `log.previous.txt` | Both | Application log; `log.txt` rolls to `log.previous.txt` after 1 MiB |
| `lyrics-cache/` | Agent | Lyrics cached as `.lrc` files, one per track |
| `runtime/` | Settings app | The settings UI and WebView2 libraries, extracted from the executable on the first run of each build |
| `webview/` | Settings app | WebView2 user data |

## Behaviour

- Files written through the shared writer keep the previous version as `<name>.bak` and fall back to it when the file is unreadable.
- Uninstalling leaves the data folder in place. Deleting it resets Stagehand to defaults.

## Backup archive

**Settings**, **Advanced** (backup and restore) writes a `.zip` named `Stagehand backup <yyyy-MM-dd>.zip`.

| Entry | Content |
| :--- | :--- |
| `manifest.json` | `App` (`Stagehand`), `Version` and `Created` |
| `settings.json` | Settings and scenes |
| `lighting.json` | Lighting profiles and themes |
| `rules.json` | Automation rules |
| `keymaps.json` | Keyboard keymaps |

Restore reads the archive, shows what would change in each part, and writes only the parts that are ticked. Entries larger than 32 MiB are refused.
