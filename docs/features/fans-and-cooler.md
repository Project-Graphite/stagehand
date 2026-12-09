# Fans and cooler

The fan and cooler screens are the small displays on the case's fans and the CPU cooler, controlled through L-Connect 3.

The **Fans and cooler** page lists the screens L-Connect 3 reports. It shows `No fan or cooler screens found` when none exist and `L-Connect 3 isn't running` when the service is unavailable. The cooler is shown as `HydroShift II OLED Curve`.

## Fan screens

| Control | Description |
| :--- | :--- |
| `Brightness` | Brightness of each fan group, 1 to 100 percent |
| `Rotation` | Turns the picture on every screen; playback restarts |
| `Startup screen` | What the fans show before L-Connect 3 takes over |

## Cooler screen

| Control | Description |
| :--- | :--- |
| `Cooler screen now` | Live preview of what the cooler shows |
| `Brightness` | 1 to 100 percent |
| `Tubes` | Which way the pump tubes leave the cooler: `Top` or `Bottom` |
| `Clock when offline` | Shows the time while L-Connect 3 is not running |
| `Screen saver` | Every 5, 10, 15, 30, 45 or 60 minutes L-Connect 3 swaps the picture for a rest picture to protect the OLED pixels, then switches back. `Stay black for` sets how long a black screensaver stays, and the screen also drops to zero brightness |

With the screen saver off, the same picture stays lit all the time, which can burn into an OLED screen.

## Relationship to other features

- The screens switch (see [Case switches](switches.md)) turns these screens off with the case screen, and `ScreensExcluded` leaves chosen screens alone.
- A [theme](lighting.md) can set cooler and fan content.
- Music sync can drive the fans and cooler (`MusicSyncFans`).
