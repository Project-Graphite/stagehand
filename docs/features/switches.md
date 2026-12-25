# Case switches

The case switches turn the case's RGB lighting and screens off and on, and put each back exactly as it was.

## Switches

| Switch | Label | Effect |
| :--- | :--- | :--- |
| Lights | `RGB lighting` | Switches off the lights reachable through L-Connect 3 and OpenRGB |
| Screens | `Screens` | Switches off the cooler screen, the fan screens and the case screen. The screens can take a few seconds to switch |

Both appear on **Home** and at the top of **Lighting**, and need L-Connect 3. `What the switches control` on **Lighting** unticks devices and screens the switches leave alone (`LightsExcluded`, `ScreensExcluded`).

## Behaviour

`CaseSwitches` records what it is about to change in `switches.json`, applies the change and restores it when the switch is turned on.

- Lights are switched off by posting a static black effect over L-Connect 3's lighting, and restored from a snapshot.
- Screens record the cooler screen state, each fan screen's brightness and the case screen's brightness or backlight. While screens are off the agent re-applies the off state every 30 seconds.
- Keyboard and microphone lighting go dark with the lights switch when `OffWithCase` is on.

## Hotkeys

**Settings**, **Shortcuts** assigns a global hotkey to each switch (`HotkeyLights`, `HotkeyScreens`). Press the keys with Ctrl, Alt, Shift or Win; Backspace clears the shortcut. A combination that another application already holds is refused.

Another app on this PC can press the same shortcuts and read the switches over the [local HTTP interface](../reference/local-http.md).

## In other apps

Lattice, Slate and Duet know nothing about Stagehand. Each takes a mod from this repository: copy its folder to the place below. Lattice notices it at once; start Slate and Duet again.

| App | Copy | Into | Then turn on **Stagehand** under | What it adds |
| :--- | :--- | :--- | :--- | :--- |
| [Lattice](https://github.com/Project-Graphite/lattice) | `mods/lattice/stagehand` | `%LOCALAPPDATA%\Lattice\mods` | **Customise**, **Mods**, **Your own** | **Case lights**, **Case screens** and **Everything off** in its search (`Ctrl+K`) |
| [Slate](https://github.com/Project-Graphite/slate) | `mods/slate/stagehand` | `%LOCALAPPDATA%\Slate\mods` | **Mods**, **Personal mods** | The three switches as keys, voice commands and routine steps, Spotify through Stagehand, and the devices' screens off with Everything off |
| [Duet](https://github.com/Project-Graphite/duet) | `mods/duet/stagehand` | `%LOCALAPPDATA%\Duet\mods` | **Settings**, **More options**, **Personal mods** | The three switches on the phone and in `Ctrl+K`, and the monitors on while the phone shows the PC's screen |

## Everything off

The `Everything off` hotkey (`HotkeyAllOff`) is for leaving the PC on overnight. It switches the lights and the screens off, then turns every monitor off. A real mouse move, click or key press turns the monitors back on and switches back on the lights and screens it switched off; a switch that was already off stays off.

Some mice send empty reports while idle, and Windows sometimes turns the monitors back on by itself. While everything is off, a monitor wake without real input within 300 ms is undone. Each ignored wake and the final wake are written to the log.

While someone views this PC from another device, for example from a phone with Duet, the monitors stay on so there is a picture to send, and what they click or type does not end Everything off: the lights and screens stay off. The monitors turn off again when the viewing ends. A real mouse move, click or key press at the PC still ends it.

With the [Slate mod](#in-other-apps) on, the screens of its tablets and phones go off and on together with Everything off.

## Sleep timer

The sleep timer on **Home** (fade length and what it turns off under **Settings**, **General**) fades the music out, pauses it and then optionally switches the case off.

| Setting | Default | Description |
| :--- | :--- | :--- |
| `SleepFadeSeconds` | `60` | Fade-out length, 5 to 180 seconds |
| `SleepLights` | `true` | Then turn off the case lights |
| `SleepScreens` | `true` | Then turn off the case screens |

The running timer is stored in `sleep-timer.json`.
