import type { IconName } from '../../../shared/components/ui/index.ts';
import type { ActionType, AutomationRule, LightingLibrary, RuleAction, RuleTrigger, Scene, ThemeKeyboard, ThemeMic, TriggerType } from '../../../shared/bridge/bridge.ts';
import { keyboardSummary, micSummary, newKeyboardLook, newMicLook } from '../../../shared/components/DeviceLooks.tsx';

export const triggerChoices: { value: TriggerType; label: string; icon: IconName }[] = [
  { value: 'time', label: 'Between two times', icon: 'clock' },
  { value: 'game', label: 'A full-screen game is running', icon: 'play' },
  { value: 'appRunning', label: 'A program is running', icon: 'square' },
  { value: 'appFocused', label: 'A program is in front', icon: 'panelLeft' },
  { value: 'musicPlaying', label: 'Music is playing', icon: 'music' },
  { value: 'musicStopped', label: 'Nothing is playing', icon: 'disc' },
  { value: 'idle', label: 'The PC has been idle', icon: 'power' },
  { value: 'gpuHot', label: 'The graphics card is hot', icon: 'cpu' },
  { value: 'locked', label: 'The PC is locked', icon: 'info' },
  { value: 'agentWorking', label: 'A coding agent is working', icon: 'terminal' },
  { value: 'agentWaiting', label: 'A coding agent is waiting for you', icon: 'terminal' },
];

export const actionChoices: { value: ActionType; label: string; channel: string; icon: IconName }[] = [
  { value: 'scene', label: 'Show a scene on the case screen', channel: 'scene', icon: 'monitor' },
  { value: 'profile', label: 'Apply a lighting profile', channel: 'look', icon: 'sparkles' },
  { value: 'theme', label: 'Apply a theme', channel: 'look', icon: 'image' },
  { value: 'lightsOff', label: 'Turn the lights off', channel: 'light', icon: 'power' },
  { value: 'colour', label: 'Light the case in one colour', channel: 'light', icon: 'sparkles' },
  { value: 'pulseRed', label: 'Pulse the lights red', channel: 'light', icon: 'warn' },
  { value: 'screensOff', label: 'Turn the screens off', channel: 'screens', icon: 'panel' },
  { value: 'volume', label: "Set the playing app's volume", channel: 'volume', icon: 'music' },
  { value: 'keyboardEffect', label: 'Set the keyboard lighting', channel: 'keyboard', icon: 'keyboard' },
  { value: 'micMode', label: 'Set the mic lighting', channel: 'mic', icon: 'mic' },
];

export const channelOf = (type: ActionType) => actionChoices.find((choice) => choice.value === type)!.channel;

const colourNames: Record<string, string> = {
  '#FF2D2D': 'red',
  '#FF7A00': 'orange',
  '#FFD000': 'yellow',
  '#00E65A': 'green',
  '#00D9FF': 'cyan',
  '#2D6BFF': 'blue',
  '#9B3DFF': 'purple',
  '#FF2DAA': 'pink',
  '#FFFFFF': 'white',
};

export function newTrigger(type: TriggerType): RuleTrigger {
  return { Type: type, Start: '22:00', End: '07:00', App: '', Number: type === 'gpuHot' ? 85 : 10 };
}

export interface Context {
  scenes: Scene[];
  library: LightingLibrary | null;
}

export function newAction(type: ActionType, context: Context): RuleAction {
  const values: Partial<Record<ActionType, string | undefined>> = { scene: context.scenes[0]?.Id, profile: context.library?.profiles[0]?.Id, theme: context.library?.themes[0]?.Id, colour: '#9B3DFF', volume: '30', keyboardEffect: JSON.stringify(newKeyboardLook()), micMode: JSON.stringify(newMicLook()) };
  return { Type: type, Value: values[type] ?? '' };
}

function describeTrigger(trigger: RuleTrigger): string {
  switch (trigger.Type) {
    case 'time':
      return `from ${trigger.Start} to ${trigger.End}`;
    case 'game':
      return 'while a full-screen game runs';
    case 'appRunning':
      return `while ${trigger.App || 'a program'} is running`;
    case 'appFocused':
      return `while ${trigger.App || 'a program'} is in front`;
    case 'musicPlaying':
      return 'while music plays';
    case 'musicStopped':
      return 'while nothing plays';
    case 'idle':
      return `after ${trigger.Number} min idle`;
    case 'gpuHot':
      return `while the GPU is above ${trigger.Number} °C`;
    case 'locked':
      return 'while the PC is locked';
    case 'agentWorking':
      return 'while Claude Code or Codex works';
    case 'agentWaiting':
      return 'while Claude Code or Codex waits for you';
  }
}

function describeAction(action: RuleAction, context: Context): string {
  switch (action.Type) {
    case 'scene':
      return `${context.scenes.find((scene) => scene.Id === action.Value)?.Name ?? 'missing'} scene`;
    case 'profile':
      return `${context.library?.profiles.find((profile) => profile.Id === action.Value)?.Name ?? 'missing'} lighting`;
    case 'theme':
      return `${context.library?.themes.find((theme) => theme.Id === action.Value)?.Name ?? 'missing'} theme`;
    case 'lightsOff':
      return 'lights off';
    case 'screensOff':
      return 'screens off';
    case 'colour':
      return `${colourNames[action.Value.toUpperCase()] ?? 'one-colour'} lights`;
    case 'pulseRed':
      return 'pulse red';
    case 'volume':
      return `volume ${action.Value}%`;
    case 'keyboardEffect':
      return keyboardSummary(JSON.parse(action.Value) as ThemeKeyboard).toLowerCase();
    case 'micMode':
      return micSummary(JSON.parse(action.Value) as ThemeMic).toLowerCase();
  }
}

const capitalised = (text: string) => `${text.charAt(0).toUpperCase()}${text.slice(1)}`;

export function summarize(rule: AutomationRule, context: Context) {
  return {
    when: capitalised(rule.Triggers.map(describeTrigger).join(rule.Match === 'Any' ? ' or ' : ' and ')),
    then: rule.Actions.map((action) => describeAction(action, context)),
  };
}
