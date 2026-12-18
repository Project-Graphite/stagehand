# Automations

An automation is a rule that applies actions while its triggers hold.

Rules are stored in `rules.json`. The agent evaluates them once a second against the sampled state of the PC. Rules are listed highest priority first, and the list can be reordered.

## Rules

| Field | Description |
| :--- | :--- |
| `Name` | Required |
| `Enabled` | A disabled rule never applies |
| `Match` | `All` or `Any` of the triggers |
| `Triggers` | At least one |
| `Actions` | At least one, with at most one action per channel |

Night mode, Heat alert and Game mode exist as starting rules.

## Triggers

| Type | Holds when | Parameters |
| :--- | :--- | :--- |
| `time` | The time of day is inside a window | `Start`, `End`, which must differ |
| `game` | A game is detected | None |
| `appRunning` | A program is running | `App` |
| `appFocused` | A program has focus | `App` |
| `musicPlaying` | Music is playing | None |
| `musicStopped` | Music is not playing | None |
| `idle` | The PC has been idle | `Number`, 1 to 600 minutes |
| `gpuHot` | GPU temperature is above a limit | `Number`, 40 to 110 degrees Celsius |
| `locked` | The PC is locked | None |
| `agentWorking` | A Claude Code or Codex session active in the last 30 minutes is working, checked every 5 seconds | None |
| `agentWaiting` | A Claude Code or Codex session active in the last 30 minutes is waiting for you | None |

Game detection treats exclusive full-screen as a game. A borderless full-screen window counts as a game unless it is the music player's own, and, when a GPU is present, only while GPU load is at least 30 percent. A program name is entered without `.exe`.

## Actions

Each action belongs to a channel. A rule can change each channel only once.

| Action | Channel | Value |
| :--- | :--- | :--- |
| `scene` | scene | Scene id |
| `profile` | look | Lighting profile |
| `theme` | look | Lighting theme |
| `lightsOff` | light | None |
| `colour` | light | A colour |
| `pulseRed` | light | None |
| `screensOff` | screens | None |
| `volume` | volume | Volume percent for the playing app; the earlier volume is restored when the rule stops holding |
| `keyboardEffect` | keyboard | Keyboard lighting |
| `micMode` | mic | Microphone lighting |

When several rules want the same channel, the higher-priority rule wins; `automation-state.json` records which rules are active and which are covered.

## Starting rules

| Rule | Trigger | Actions |
| :--- | :--- | :--- |
| Night mode (`night`) | `time` window | `lightsOff`, `screensOff` |
| Heat alert (`heat`) | `gpuHot` | `pulseRed` |
| Game mode (`game`) | `game` | `scene` (the Gaming scene), `colour` |

Rules are validated on save, including that scenes, profiles and themes they reference exist.
