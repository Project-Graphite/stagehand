export type SceneBackground = 'Cover' | 'Media' | 'Wallpaper' | 'Plain';
export type VisualizerStyle = 'Off' | 'Bars' | 'Mirror' | 'Wave' | 'Ribbon';

export interface Backdrop {
  Background: SceneBackground;
  MediaPath: string;
  MediaZoom: number;
  MediaFocusX: number;
  MediaFocusY: number;
  WallpaperFile: string;
  Blur: number;
  Brightness: number;
  Saturation: number;
}

export interface LightCorrection {
  Warmth: number;
  Red: number;
  Green: number;
  Blue: number;
}

export interface DeviceWhite extends LightCorrection {
  Id: string;
}

export interface MicLight extends LightCorrection {
  Mode: 'Off' | 'Colour' | 'Case';
  Colour: string;
  Brightness: number;
  OffWithCase: boolean;
  FollowGlitch: boolean;
  FollowMusic: boolean;
}

export interface KeyboardLight extends LightCorrection {
  Mode: 'Off' | 'Own' | 'Case';
  Effect: number;
  Speed: number;
  Colour: string;
  Brightness: number;
  OffWithCase: boolean;
  FollowGlitch: boolean;
  FollowMusic: boolean;
  DimWhite: LightCorrection | null;
}

export interface KeyboardState {
  highestEffect: number;
  macroCount: number;
  macros: number[];
  layers: number;
  keymap: number[];
  encoders: number[] | null;
}

export interface WidgetPlacement {
  Widget: string;
  X: number;
  Y: number;
  Width: number;
  Height: number;
  Scale: number;
  AlignX: WidgetAlign;
  AlignY: WidgetAlign;
  Tile: boolean;
}

export type WidgetAlign = '' | 'Start' | 'Center' | 'End';
type ClockWeight = 'Light' | 'Regular' | 'Bold';
export type ScreenStyle = 'Default' | 'Ember' | 'Cyber';
type PcStyle = 'Auto' | 'Tiles' | 'Bars' | 'Compact';

export interface SceneOptions {
  ClockHour24: boolean;
  ClockSeconds: boolean;
  ClockDate: boolean;
  ClockDateStyle: 'Full' | 'Short' | 'Numeric';
  ClockWeight: ClockWeight;
  PcCpu: boolean;
  PcGpu: boolean;
  PcVram: boolean;
  PcRam: boolean;
  PcStyle: PcStyle;
  PcDetails: boolean;
  PcHistory: boolean;
  NetworkDown: boolean;
  NetworkUp: boolean;
  NetworkPing: boolean;
  NetworkHistory: boolean;
  CoverRadius: number;
  CoverShadow: boolean;
  CoverTitle: boolean;
  CoverArtist: boolean;
  DetailsProgress: boolean;
  DetailsAlbum: boolean;
  DetailsTrack: boolean;
  WeatherCondition: boolean;
  WeatherRange: boolean;
  WeatherHourly: boolean;
  AgentsClaude: boolean;
  AgentsCodex: boolean;
  FpsLows: boolean;
  FpsFrameTime: boolean;
  FpsHistory: boolean;
  DrivesSpeed: boolean;
}

export interface Scene {
  Id: string;
  Name: string;
  UseSharedBackground: boolean;
  Background: SceneBackground;
  MediaPath: string;
  MediaZoom: number;
  MediaFocusX: number;
  MediaFocusY: number;
  WallpaperFile: string;
  Blur: number;
  Brightness: number;
  Saturation: number;
  LyricSize: 'Inherit' | 'S' | 'M' | 'L' | 'XL';
  Layout: string;
  Widgets: string[];
  Placements: WidgetPlacement[];
  Scrim: 'Gradient' | 'Flat' | 'None';
  Visualizer: VisualizerStyle;
  VisualizerColor: string;
  VisualizerOpacity: number;
  VisualizerHeight: number;
  VisualizerPosition: 'Bottom' | 'Top';
  Dim: number;
  Accent: string;
  TextColor: string;
  MirrorLighting: boolean;
  MirrorGlitch: boolean;
  MirrorMusic: boolean;
  MirrorIntensity: number;
  MirrorLayer: 'Behind' | 'Over';
  Style: ScreenStyle;
  GlassCards: boolean;
  Options: SceneOptions;
}

export interface Settings {
  Scenes: Scene[];
  SceneMusic: string;
  SceneIdle: string;
  SceneOverride: string;
  WeatherCity: string;
  WeatherLatitude: number;
  WeatherLongitude: number;
  WeatherFahrenheit: boolean;
  LyricOffsetSeconds: number;
  KeepSpotifyPatched: boolean;
  KeepMouseOff: boolean;
  IdleAfterPauseSeconds: number;
  RomanizeMode: 'Off' | 'Below' | 'Only';
  Highlight: 'Lines' | 'Words';
  Display: string;
  LyricFont: string;
  LyricSize: 'S' | 'M' | 'L' | 'XL';
  LyricAlign: 'Left' | 'Center';
  HighlightColor: 'White' | 'Cover' | 'Lighting';
  LightsExcluded: string;
  ScreensExcluded: string;
  ShowTrayIcon: boolean;
  SleepLights: boolean;
  SleepScreens: boolean;
  HotkeyLights: string;
  HotkeyScreens: string;
  HotkeyAllOff: string;
  MicGainDb: number | null;
  MicHoldDevices: string[];
  MicHoldPercent: number;
  SilencedApps: string[];
  SilencedOutputs: string[];
  MusicSync: boolean;
  MusicSyncMode: 'Spectrum' | 'Pulse' | 'Wave' | 'Meter';
  MusicSyncFans: boolean;
  CalibrateWhite: boolean;
  CaseWhite: DeviceWhite[];
  MicLight: MicLight;
  KeyboardLight: KeyboardLight;
  WhitePreview: '' | 'Case' | 'Mic' | 'Keyboard' | 'KeyboardDim';
  Backdrop: Backdrop;
  BackdropMigrated: boolean;
  TransitionSeconds: number;
  LyricActiveColor: string;
  LyricInactiveColor: string;
  LyricLineSpacing: number;
  LyricGlow: number;
  LyricAnimation: number;
  LyricVisibleLines: number;
  MusicSyncSensitivity: number;
  MusicSyncSmoothing: number;
  MusicSyncBrightness: number;
  MusicSyncColor: string;
  MusicSyncFanIntensity: number;
  MusicSyncFanStyle: 'Brightness' | 'Animated';
  MusicSyncFanEffect: number;
  Ambient: boolean;
  AmbientDisplay: string;
  AmbientFps: number;
  AmbientSmoothing: number;
  AmbientSaturation: number;
  AmbientBrightness: number;
  AmbientBlackBars: boolean;
  CoverMotion: number;
  HoverControls: boolean;
  KeepWindowsOff: boolean;
  SleepFadeSeconds: number;
  Favourites: string[];
}

interface DisplayInfo {
  id: string;
  label: string;
}

export interface SlotInfo {
  label: string;
  default: string;
  weight: number;
  fixed: number;
  gap: number;
  edge: number;
  minWidth: number;
  line: boolean;
  tile: boolean;
}

export interface LayoutInfo {
  id: string;
  name: string;
  scrim: 'Gradient' | 'Flat' | 'None';
  slots: SlotInfo[];
}

interface WidgetInfo {
  id: string;
  label: string;
}

export interface WallpaperItem {
  file: string;
  title: string;
  type: string;
  preview: string | null;
}

export interface WallpaperList {
  available: boolean;
  items: WallpaperItem[];
}

export interface CityResult {
  label: string;
  latitude: number;
  longitude: number;
}

export interface AppInfo {
  version: string;
  startWithWindows: boolean;
  displays: DisplayInfo[];
  fonts: string[];
  layouts: LayoutInfo[];
  widgets: WidgetInfo[];
  lyricsScreen: { name: string; width: number; height: number } | null;
  gpuName: string | null;
  hotGpuTemperature: number;
  micGainDb: number | null;
  hasMic: boolean;
  micLights: boolean;
  keyboard: boolean;
  fpsAllowed: boolean;
}

export interface AmbientPreview {
  monitors: (DisplayInfo & { primary: boolean })[];
  available: boolean;
  top?: string[];
  bottom?: string[];
  left?: string[];
  right?: string[];
  bars?: { x: number; y: number; width: number; height: number };
}

export interface AudioDevices {
  microphones: string[];
  outputs: string[];
  apps: string[];
}

interface QueuedTrack {
  title: string;
  artist: string;
  cover: string;
}

export interface SpotifyRemote {
  liked: boolean;
  queue: QueuedTrack[];
}

export interface NowPlaying {
  title: string;
  artist: string;
  album: string;
  durationSeconds: number;
  positionSeconds: number;
  playing: boolean;
  shuffle: boolean | null;
  repeat: 'None' | 'Track' | 'List' | null;
  volume: number | null;
  spotify: SpotifyRemote | null;
  artwork: string | null;
  lyrics: string;
  lyricsSource: string;
  nudgeSeconds: number;
}

export interface PcReading {
  CpuName: string | null;
  CpuLoad: number | null;
  CpuClockGhz: number | null;
  GpuName: string | null;
  GpuTemperature: number | null;
  GpuLoad: number | null;
  GpuPowerWatts: number | null;
  GpuFanPercent: number | null;
  VramUsedGb: number | null;
  VramTotalGb: number | null;
  RamUsedGb: number;
  RamTotalGb: number;
}

export interface CaseDevice {
  id: string;
  name: string;
}

export interface CaseState {
  available: boolean;
  lightsOff: boolean;
  screensOff: boolean;
  lightDevices: CaseDevice[];
  screenDevices: CaseDevice[];
}

export interface ScreenPreview {
  url: string;
  video: boolean;
}

interface FanScreen {
  pos: number;
  preview: ScreenPreview | null;
}

export interface FanGroup {
  hubId: string;
  name: string;
  brightness: number;
  restoreLevel: number;
  rotation: number;
  screens: FanScreen[];
}

export interface CoolerScreen {
  on: boolean;
  brightness: number;
  offlineClock: boolean;
  tubeOrientation: number;
  split: number;
  look: CoolerLook;
  template2d: string;
  template3d: string;
  themeInfoId: string;
  preview: ScreenPreview | null;
  overlay: string | null;
  screensaver: CoolerScreensaver;
}

type CoolerLook = '2d' | '3d' | 'theme';

export interface CoolerScreensaver {
  mode: 'black' | 'animation' | 'video' | 'off';
  interval: number;
  seconds: number;
}

export interface ScreensState {
  fans: FanGroup[];
  cooler: CoolerScreen | null;
}

export type TemplateKind = 'fan' | 'startup' | 'cooler2d' | 'cooler3d' | 'theme';

export interface ScreenTemplate {
  id: string;
  preview: string | null;
  scope: number;
  type: number;
  landscape?: boolean;
}

export interface EffectInfo {
  Id: number;
  Name: string;
  Colors: string[];
  Speed: boolean;
  Direction: boolean;
  Software: boolean;
  Amount: boolean;
  DefaultSpeed: number;
}

export interface EffectSetting {
  Effect: number;
  Colors: string[];
  Speed: number;
  Brightness: number;
  Direction: number;
  Amount: number;
}

export interface DeviceLighting {
  Id: string;
  Included: boolean;
  Reverse: boolean;
  Warmth: number;
  Red: number;
  Green: number;
  Blue: number;
  Effect: EffectSetting;
}

export interface LightingProfile {
  Id: string;
  Name: string;
  Together: boolean;
  All: EffectSetting;
  Devices: DeviceLighting[];
}

export interface ThemeCooler {
  Look: CoolerLook;
  Template: string;
}

export interface ThemeFan {
  Hub: string;
  Pos: number;
  Template: string;
  Scope: number;
  All: boolean;
}

export interface ThemeKeyboard {
  Mode: 'Own' | 'Case';
  Effect: number;
  Speed: number;
  Colour: string;
  Brightness: number;
  FollowGlitch: boolean;
  FollowMusic: boolean;
}

export interface ThemeMic {
  Mode: MicLight['Mode'];
  Colour: string;
  Brightness: number;
  FollowGlitch: boolean;
  FollowMusic: boolean;
}

export interface LightingTheme {
  Id: string;
  Name: string;
  Profile: string;
  ChangesCaseScreen: boolean;
  Screen: 'Stagehand' | 'L-Connect';
  Template: string;
  Scene: string | null;
  Cooler: ThemeCooler | null;
  Fans: ThemeFan[];
  Keyboard: ThemeKeyboard | null;
  Mic: ThemeMic | null;
}

export interface SavedKeymap {
  Id: string;
  Name: string;
  Saved: string;
  Keymap: number[];
  Encoders: number[] | null;
}

export interface BackupChange {
  area: string;
  added: string[];
  removed: string[];
  changed: string[];
}

export interface BackupPart {
  id: string;
  label: string;
  changes: BackupChange[];
}

export interface BackupPreview {
  name: string;
  created: string;
  parts: BackupPart[];
}

export interface LightingLibrary {
  profiles: LightingProfile[];
  themes: LightingTheme[];
  activeProfile: string;
  activeTheme: string;
}

interface ScreenInfo {
  mode: 'Stagehand' | 'L-Connect';
  templates: { id: string; landscape: boolean }[] | null;
  current: string | null;
}

export interface LightingState extends LightingLibrary {
  available: boolean;
  effects: EffectInfo[];
  devices: CaseDevice[];
  screen: ScreenInfo | null;
}

export interface SleepState {
  until: string | null;
}

export type TriggerType = 'time' | 'game' | 'appRunning' | 'appFocused' | 'musicPlaying' | 'musicStopped' | 'idle' | 'gpuHot' | 'locked' | 'agentWorking' | 'agentWaiting';
export type ActionType = 'scene' | 'profile' | 'theme' | 'lightsOff' | 'screensOff' | 'colour' | 'pulseRed' | 'volume' | 'keyboardEffect' | 'micMode';

export interface RuleTrigger {
  Type: TriggerType;
  Start: string;
  End: string;
  App: string;
  Number: number;
}

export interface RuleAction {
  Type: ActionType;
  Value: string;
}

export interface AutomationRule {
  Id: string;
  Name: string;
  Enabled: boolean;
  Match: 'All' | 'Any';
  Triggers: RuleTrigger[];
  Actions: RuleAction[];
}

interface AutomationState {
  Active: string[];
  Covered: string[];
}

export interface DiagnosticCheck {
  id: 'openrgb' | 'lconnect' | 'keyboard' | 'mic' | 'spicetify';
  label: string;
  ok: boolean;
  detail: string;
}

export interface DiagnosticsReport {
  version: string;
  checks: DiagnosticCheck[];
  agent: { running: boolean; uptimeSeconds: number | null; version: string | null };
  errors: string[];
  log: string[];
}

export interface UpdateInfo {
  current: string;
  latest: string | null;
  available: boolean;
  releaseUrl: string | null;
  downloadUrl: string | null;
  checkedAt: string | null;
  offline: boolean;
}

export interface HostEvents {
  nowPlaying: NowPlaying | null;
  pc: PcReading;
  case: CaseState;
  lighting: LightingLibrary;
  sleep: SleepState;
  automations: AutomationState;
  themeStep: string;
  settings: Settings;
  keymapProgress: number;
}

export interface Rect {
  x: number;
  y: number;
  width: number;
  height: number;
  clipTop: number;
  clipBottom: number;
}

export interface HostMethods {
  'state.get': [void, { settings: Settings; app: AppInfo }];
  'settings.set': [Partial<Settings>, Settings];
  'startup.set': [{ enabled: boolean }, boolean];
  'pc.watch': [{ on: boolean }, void];
  'case.get': [void, CaseState];
  'case.setLights': [{ on: boolean }, CaseState];
  'case.setScreens': [{ on: boolean }, CaseState];
  'lighting.get': [void, LightingState];
  'lighting.profile.create': [{ name: string; copyFrom: string }, LightingLibrary];
  'lighting.profile.save': [{ profile: LightingProfile }, LightingLibrary];
  'lighting.profile.apply': [{ id: string }, LightingLibrary];
  'lighting.profile.delete': [{ id: string }, LightingLibrary];
  'lighting.theme.save': [{ theme: LightingTheme }, LightingLibrary];
  'lighting.theme.apply': [{ id: string }, LightingLibrary];
  'lighting.theme.delete': [{ id: string }, LightingLibrary];
  'lighting.theme.snapshot': [void, LightingTheme];
  'screens.get': [void, ScreensState];
  'screens.templates': [{ kind: TemplateKind }, ScreenTemplate[]];
  'screens.fan.brightness': [{ hubId: string; level: number }, ScreensState];
  'screens.fan.rotation': [{ hubId: string; rotation: number }, ScreensState];
  'screens.fan.template': [{ hubId: string; pos: number; id: string; scope: number; all: boolean }, ScreensState];
  'screens.fan.startup': [{ hubId: string; pos: number; id: string; all: boolean }, ScreensState];
  'screens.cooler.set': [Partial<Pick<CoolerScreen, 'on' | 'brightness' | 'offlineClock' | 'tubeOrientation'>>, ScreensState];
  'screens.cooler.apply': [{ kind: CoolerLook; id: string }, ScreensState];
  'screens.background': [{ hubId: string; pos: number }, ScreensState | null];
  'screens.cooler.screensaver': [{ mode: CoolerScreensaver['mode']; interval: number; seconds: number }, ScreensState];
  'sleep.start': [{ minutes: number }, SleepState];
  'sleep.cancel': [void, SleepState];
  'sync.nudge': [{ step: number }, number];
  'media.control': [{ action: 'playPause' | 'next' | 'previous' | 'shuffle' | 'repeat' }, void];
  'media.seek': [{ seconds: number }, void];
  'media.volume': [{ level: number }, void];
  'spotify.like': [{ liked: boolean }, void];
  'background.choose': [void, string | null];
  'scene.apply': [{ id: string }, Settings];
  'rules.get': [void, AutomationRule[]];
  'rules.save': [{ rule: AutomationRule }, AutomationRule[]];
  'rules.delete': [{ id: string }, AutomationRule[]];
  'rules.reorder': [{ ids: string[] }, AutomationRule[]];
  'apps.running': [void, string[]];
  'audio.get': [void, AudioDevices];
  'keyboard.get': [void, KeyboardState];
  'keyboard.macros.save': [{ macros: number[] }, number[]];
  'lighting.preview': [Partial<Pick<Settings, 'KeyboardLight' | 'MicLight' | 'MusicSyncBrightness'>>, boolean];
  'keyboard.preview': [{ effect: number }, void];
  'keyboard.key.set': [{ layer: number; row: number; column: number; keycode: number }, number];
  'keyboard.encoder.set': [{ layer: number; encoder: number; clockwise: boolean; keycode: number }, number];
  'keyboard.pressed': [void, boolean[]];
  'keyboard.backup.save': [void, boolean];
  'keyboard.backup.load': [void, KeyboardState | null];
  'keymaps.get': [void, SavedKeymap[]];
  'keymaps.save': [{ name: string }, SavedKeymap[]];
  'keymaps.add': [{ name: string; keymap: number[]; encoders: number[] | null }, SavedKeymap[]];
  'keymaps.rename': [{ id: string; name: string }, SavedKeymap[]];
  'keymaps.delete': [{ id: string }, SavedKeymap[]];
  'keymaps.apply': [{ id: string }, KeyboardState];
  'dialog.openText': [{ title: string; filter: string }, { name: string; text: string } | null];
  'dialog.saveText': [{ title: string; filter: string; fileName: string; text: string }, boolean];
  'backup.export': [void, boolean];
  'backup.open': [void, BackupPreview | null];
  'backup.restore': [{ parts: string[] }, void];
  'mic.lightMode.get': [void, number | null];
  'mic.lightMode.set': [{ mode: number }, number | null];
  'ambient.preview': [void, AmbientPreview];
  'white.calibration': [void, DeviceWhite[]];
  'wallpaper.list': [void, WallpaperList];
  'weather.search': [{ query: string }, CityResult[]];
  'hotkey.set': [{ name: 'Lights' | 'Screens' | 'AllOff'; keyCode: number; ctrl: boolean; alt: boolean; shift: boolean; win: boolean }, Settings];
  'hotkey.clear': [{ name: 'Lights' | 'Screens' | 'AllOff' }, Settings];
  'preview.place': [Rect | null, void];
  'app.stop': [void, void];
  'app.open': [{ url: string }, void];
  'diagnostics.get': [void, DiagnosticsReport];
  'diagnostics.openLogFolder': [void, void];
  'update.check': [{ force: boolean }, UpdateInfo];
  'spicetify.repair': [void, { ok: boolean; detail: string }];
  'fps.allow': [void, boolean];
}

type Method = keyof HostMethods;
type Listener<K extends keyof HostEvents> = (data: HostEvents[K]) => void;

interface WebView {
  postMessage(message: unknown): void;
  addEventListener(type: 'message', handler: (event: MessageEvent) => void): void;
}

export interface Host {
  call<M extends Method>(method: M, ...params: HostMethods[M][0] extends void ? [] : [HostMethods[M][0]]): Promise<HostMethods[M][1]>;
  on<K extends keyof HostEvents>(event: K, listener: Listener<K>): () => void;
  mediaUrl(path: string): string;
}

function webviewHost(webview: WebView): Host {
  const pending = new Map<number, { resolve: (value: unknown) => void; reject: (error: Error) => void }>();
  const listeners = new Map<string, Set<(data: unknown) => void>>();
  let next = 1;
  webview.addEventListener('message', (event) => {
    const message = event.data as { id?: number; ok?: boolean; result?: unknown; error?: string; event?: string; data?: unknown };
    if (message.id !== undefined) {
      const waiting = pending.get(message.id);
      pending.delete(message.id);
      if (message.ok) waiting?.resolve(message.result);
      else waiting?.reject(new Error(message.error ?? 'Stagehand could not do that.'));
    } else if (message.event) listeners.get(message.event)?.forEach((listener) => listener(message.data));
  });
  return {
    call(method, ...params) {
      const id = next++;
      return new Promise((resolve, reject) => {
        pending.set(id, { resolve: resolve as (value: unknown) => void, reject });
        webview.postMessage({ id, method, params: params[0] ?? null });
      });
    },
    on(event, listener) {
      const set = listeners.get(event) ?? new Set();
      listeners.set(event, set);
      set.add(listener as (data: unknown) => void);
      return () => set.delete(listener as (data: unknown) => void);
    },
    mediaUrl: (path) => `https://media.stagehand/media?path=${encodeURIComponent(path)}`,
  };
}

const webview = (window as unknown as { chrome?: { webview?: WebView } }).chrome?.webview;

function missingHost(): never {
  throw new Error('Stagehand settings only run inside the Stagehand window.');
}

export const host: Host = webview ? webviewHost(webview) : import.meta.env.DEV ? (await import('./mock.ts')).mockHost : missingHost();
