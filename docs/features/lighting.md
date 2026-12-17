# Lighting

Lighting covers the case's RGB devices, which Stagehand drives through L-Connect 3 and its OpenRGB server.

The **Lighting** page has the tabs **Profiles**, **Themes**, **Music sync**, **Ambient** and **White correction**. Everything but white correction for the keyboard and the mic needs L-Connect 3 running; otherwise the page shows `L-Connect 3 isn't running`.

## Profiles

A profile remembers the effect, colours, speed, brightness and direction of every light, either as one look for all devices or per device (`Lighting mode`). The active profile is restored after lights off, music sync and automations. Profiles and themes are stored in `lighting.json`.

Each device in a profile has an effect, up to a number of colours, speed, brightness, direction (with `Flip direction`) and a glitch amount. The Glitch effect adds flashes, strobes and tears to the lights, and keyboard and microphone lighting can follow it.

## Themes

A theme sets a look for the whole rig: a profile, optionally a scene for the case screen (`ChangesCaseScreen`), settings for the cooler and fans, and the keyboard and microphone lighting. An automation can apply a theme.

## Music sync

Music sync makes the motherboard, RAM and GPU lights follow the music while it plays, LED by LED. The normal lighting returns when it stops. Audio is taken from the system output.

| Setting | Values | Description |
| :--- | :--- | :--- |
| `MusicSyncMode` | `Spectrum`, `Pulse` | `Spectrum` maps each LED to a frequency band; `Pulse` makes everything breathe with the beat |
| `MusicSyncColor` | `Default`, `Cover`, `Profile`, `Rainbow`, a colour | `Default` is rainbow for `Spectrum` and the screen's accent for the rest |
| `MusicSyncSensitivity`, `MusicSyncSmoothing`, `MusicSyncBrightness` | numbers | Fine-tuning |
| `MusicSyncFans` | boolean | Include the wireless fans and the cooler |
| `MusicSyncFanStyle`, `MusicSyncFanEffect`, `MusicSyncFanIntensity` | | Fan and cooler behaviour |

The wireless fans show a change about a second after it is sent, so they change on the first beat of a bar. The cooler reacts at once and pulses with every beat. Music sync takes over from ambient lighting while music plays.

## Ambient lighting

Ambient lighting takes the case lights' colours from the edges of a monitor: the left side of the case from the left edge, the RAM from the right, the graphics card from the bottom and everything else from the whole picture.

| Setting | Default | Description |
| :--- | :--- | :--- |
| `Ambient` | `false` | Light the case from the screen |
| `AmbientDisplay` | empty | Monitor to sample |
| `AmbientFps` | `30` | Update rate |
| `AmbientSmoothing` | `0.25` | Smoothing |
| `AmbientSaturation` | `1.3` | Saturation |
| `AmbientBrightness` | `1` | Brightness cap |
| `AmbientBlackBars` | `true` | Ignore black bars above and below films |

## White correction

`CalibrateWhite` applies a per-device correction so white matches across the case. The **White correction** tab lists each case device, the keyboard and the microphone. The preview lights the whole case in plain white while it is open. A profile's own colour correction applies on top.

The keyboard has a second correction, **Dim keyboard**, because its white shifts as it dims. It is tuned at half brightness, applies at half brightness and below, and blends into the main keyboard correction between half and full brightness.

## Limits

- Lighting control needs L-Connect 3 x OpenRGB running. After a replug, sleep or L-Connect restart, Stagehand reconnects and reapplies the lighting.
- The keyboard and microphone are separate devices, see [Devices](devices.md).
