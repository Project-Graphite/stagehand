# Command line

`Stagehand.exe` selects its role from its arguments; `build.ps1` and `install.ps1` build and install it from source.

## Stagehand.exe

| Argument | Description |
| :--- | :--- |
| none | Opens the settings app and starts the agent if it is not running. A copy whose file name starts with `Stagehand-Setup` opens the setup window instead |
| `--agent` | Runs the agent only |
| `--install` | Installs this copy to `%LOCALAPPDATA%\Programs\Stagehand`; with `--startup` it also starts with Windows (kept when a startup shortcut already exists) |
| `--uninstall` | Removes Stagehand; with `--quiet` it skips the confirmation prompt |

## Scripts

| Command | Description |
| :--- | :--- |
| `./build.ps1 [-Version <x.y.z>]` | Builds `bin\Stagehand.exe`. Without `-Version` the version comes from the latest `vX.Y.Z` tag, or `0.0.0` |
| `./install.ps1 [-Startup]` | Builds and installs this copy; `-Startup` starts it with Windows |
| `./install.ps1 -Uninstall` | Runs the installed copy's quiet uninstall |
| `./tests/run.ps1 [-WebView2 <folder>]` | Compiles and runs the test executable; needs the WebView2 libraries from an earlier `build.ps1` or the given folder |
| `tools/build-kanji-readings.ps1` | Rebuilds `assets/kanji-readings.gz` |
