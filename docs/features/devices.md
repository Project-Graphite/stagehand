# Devices

Devices are the peripherals and audio endpoints Stagehand controls besides the case: a VIA keyboard, a microphone and per-app volume.

## Keyboard

Stagehand talks to one VIA-compatible keyboard over USB (a 6 by 15 key matrix with one encoder), identified by its USB vendor and product id in `ViaKeyboard.Models`. The keyboard must be connected by cable. **Diagnostics** reports `Connected by cable` or `Not found`. The **Keyboard** tab on **Settings** appears only when a keyboard is found.

| Feature | Description |
| :--- | :--- |
| Lighting | Effect, colour (hue and saturation), speed and brightness, written to the keyboard |
| Follow the glitch effect | Flashes and strobes land on the keyboard with the case; frames at about 13% brightness or darker switch the keyboard off, because it can't hold a colour that dim |
| Follow music sync | Pulses to the beat in the music sync colour |
| Turn off with the case lights | Goes dark with the lights shortcut and the sleep timer |
| Keymap | Edit the keys and the encoder, and save keymaps to `keymaps.json` |
| Macros | Macros `M0` to `M15` play when their key is pressed; edits stay in the settings app until saved to the keyboard |

The keyboard setting block is `KeyboardLight`; see [Configuration](../configuration.md). Automations can change the keyboard look with the `keyboardEffect` action.

## Microphone

Stagehand controls a Fifine USB microphone over HID. Gain is supported on two USB ids; lighting only on the AM8 Pro model (`HasLights`). The **Microphone** tab on **Settings** shows `Microphone not found` when none is attached.

| Feature | Setting | Description |
| :--- | :--- | :--- |
| Gain | `MicGainDb` | -20 to 12 dB in 0.5 steps, saved inside the microphone so it applies in every app |
| Fixed level | `MicHoldPercent`, `MicHoldDevices` | Call apps such as Zoom, Teams and browsers move the Windows microphone level; Stagehand puts it back within a tenth of a second |
| Lighting | `MicLight` | `Off` (the microphone's own lighting), `Colour` (own colour) or `Case` (follow the case) |

Microphone lighting can follow the glitch effect and music sync, and goes dark with the case lights when `OffWithCase` is on. Automations can change it with the `micMode` action.

## App volume

`SilencedApps` and `SilencedOutputs` keep named apps at zero volume on the ticked outputs, which keeps them out of the microphone and stream mix. The `volume` automation action sets the volume of the playing music app while a rule holds and restores it afterwards.

## Limits

- Only the device models listed above are recognised; other keyboards and microphones are not controlled.
- Keyboard lighting needs the keyboard on its cable, not a wireless connection.
