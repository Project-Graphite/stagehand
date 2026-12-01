import type { AppInfo, Settings } from './bridge.ts';
import type { IconName } from './components/ui/Icon.tsx';
import { signed } from './format.ts';

export type ChoiceValue = string | number;

export type SettingDef = {
  label: string;
  icon: IconName;
  available?: (app: AppInfo) => boolean;
} & (
  | { control: 'toggle' }
  | { control: 'range'; min: number; max: number; step: number; format: (value: number) => string; read?: (settings: Settings, app: AppInfo) => number }
  | { control: 'choice'; options: { value: ChoiceValue; label: string }[] }
  | { control: 'scene' }
);

const percent = (value: number) => `${Math.round(value * 100)}%`;
const seconds = (digits: number) => (value: number) => `${value.toFixed(digits)} s`;
const toggle = (label: string, icon: IconName): SettingDef => ({ label, icon, control: 'toggle' });
const range = (label: string, icon: IconName, min: number, max: number, step: number, format: (value: number) => string): SettingDef => ({ label, icon, control: 'range', min, max, step, format });
const choice = (label: string, icon: IconName, options: [ChoiceValue, string][]): SettingDef => ({ label, icon, control: 'choice', options: options.map(([value, text]) => ({ value, label: text })) });

const scene = (label: string): SettingDef => ({ label, icon: 'monitor', control: 'scene' });

export const settingDefs = {
  MusicSync: toggle('Music-synced lighting', 'music'),
  SleepLights: toggle('Lights off after the sleep timer', 'power'),
  SleepScreens: toggle('Screens off after the sleep timer', 'power'),
  ShowTrayIcon: toggle('Tray icon', 'settings'),
  KeepMouseOff: toggle('Keep the mouse off the lyrics screen', 'monitor'),
  HoverControls: toggle('Playback controls on hover', 'play'),
  KeepWindowsOff: toggle('Keep windows off the lyrics screen', 'monitor'),
  WeatherFahrenheit: toggle('Show °F instead of °C', 'cloud'),
  MicGainDb: { label: 'Microphone gain', icon: 'mic', control: 'range', min: -20, max: 12, step: 0.5, format: (value) => signed(value, 1, 'dB'), read: (settings, app) => settings.MicGainDb ?? app.micGainDb ?? 0, available: (app) => app.hasMic },
  LyricOffsetSeconds: range('Lyrics timing', 'clock', -1, 1.5, 0.05, (value) => signed(value, 2, 's')),
  SleepFadeSeconds: range('Sleep timer fade out', 'clock', 5, 180, 5, (value) => `${value} s`),
  TransitionSeconds: range('Scene transition', 'monitor', 0.2, 2, 0.05, seconds(2)),
  MusicSyncSensitivity: range('Music sync sensitivity', 'music', 0.5, 2, 0.05, (value) => `${value.toFixed(2)}×`),
  MusicSyncSmoothing: range('Music sync smoothing', 'music', 0.04, 0.5, 0.01, seconds(2)),
  MusicSyncBrightness: range('Music sync brightness cap', 'music', 0.1, 1, 0.05, percent),
  MusicSyncFanIntensity: range('Fan and cooler intensity', 'music', 0.2, 1, 0.05, percent),
  LyricGlow: range('Lyrics glow', 'type', 0, 1, 0.05, percent),
  LyricLineSpacing: range('Lyrics line spacing', 'type', 0.6, 1.8, 0.05, percent),
  LyricVisibleLines: range('Lyrics context lines', 'type', 1, 7, 1, String),
  LyricAnimation: range('Lyrics animation speed', 'type', 0.5, 2, 0.05, (value) => `${value.toFixed(2).replace(/0$/, '')}×`),
  MusicSyncMode: choice('Music sync effect', 'music', [['Spectrum', 'Spectrum'], ['Pulse', 'Pulse'], ['Wave', 'Wave'], ['Meter', 'Meter']]),
  LyricSize: choice('Lyrics size', 'type', [['S', 'S'], ['M', 'M'], ['L', 'L'], ['XL', 'XL']]),
  LyricAlign: choice('Lyrics alignment', 'type', [['Left', 'Left'], ['Center', 'Centre']]),
  Highlight: choice('Lyrics highlight', 'type', [['Lines', 'Line by line'], ['Words', 'Word by word']]),
  RomanizeMode: choice('Romanized lyrics', 'type', [['Off', 'Off'], ['Below', 'Below'], ['Only', 'Only']]),
  HighlightColor: choice('Automatic lyrics colour', 'type', [['White', 'White'], ['Cover', 'From cover'], ['Lighting', 'Active lighting']]),
  CoolerLightingColours: choice('Cooler follows the lighting', 'panel', [['Off', 'Off'], ['Accent', 'Accent'], ['All', 'Accent and text']]),
  IdleAfterPauseSeconds: choice('Switch to the idle scene after', 'monitor', [[5, '5 s'], [20, '20 s'], [60, '1 min']]),
  SceneMusic: scene('Scene while music plays'),
  SceneIdle: scene('Scene when nothing plays'),
} satisfies Record<string, SettingDef>;

export type SettingKey = keyof typeof settingDefs;

export const sleepChoices = [
  [15, '15 min'],
  [30, '30 min'],
  [60, '1 hour'],
  [120, '2 hours'],
] as const;

export type CoolerKind = '2d' | '3d' | 'theme';

export const fav = {
  setting: (key: SettingKey) => `setting:${key}`,
  caseLights: 'case:lights',
  caseScreens: 'case:screens',
  scene: (id: string) => `scene:${id}`,
  profile: (id: string) => `profile:${id}`,
  theme: (id: string) => `theme:${id}`,
  rule: (id: string) => `rule:${id}`,
  sleep: (minutes: number) => `sleep:${minutes}`,
  wallpaper: (file: string) => `wallpaper:${file}`,
  fanTemplate: (scope: number, id: string) => `fan:${scope}:${id}`,
  coolerTemplate: (kind: CoolerKind, id: string) => `cooler:${kind}:${id}`,
};

export function parseFavourite(id: string) {
  const split = id.indexOf(':');
  return { kind: id.slice(0, split), rest: id.slice(split + 1) };
}
