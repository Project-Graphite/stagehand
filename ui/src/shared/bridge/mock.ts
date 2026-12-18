import type { AutomationRule, CaseState, LayoutInfo, SlotInfo, CoolerScreen, EffectInfo, EffectSetting, Host, HostEvents, HostMethods, KeyboardState, LightingLibrary, SavedKeymap, Scene, ScreensState, ScreenTemplate, Settings, SleepState, TemplateKind } from './bridge.ts';
import { blankScene } from '../utils/scenes.ts';

const scene = (Id: string, Name: string, Layout: string, Widgets: string[], patch: Partial<Scene> = {}): Scene => blankScene({ Id, Name, Layout, Widgets, ...patch });

const settings: Settings = {
  Scenes: [
    scene('music', 'Music', 'LyricsSide', ['cover', 'lyrics', 'details'], { UseSharedBackground: false, Background: 'Cover', Visualizer: 'Bars' }),
    scene('idle', 'Idle', 'BackgroundOnly', [], { Dim: 0 }),
    scene('game', 'Gaming', 'StatsHud', ['clock', 'pc', 'songline']),
    scene('clock', 'Big clock', 'BigClock', ['clock'], { Dim: 0 }),
    scene('clock-stats', 'Clock and stats', 'ClockStats', ['clock', 'pc'], { Dim: 0 }),
    scene('weather', 'Weather', 'ClockStats', ['clock', 'weather'], { UseSharedBackground: false, Background: 'Wallpaper', WallpaperFile: 'G:\\Steam\\431960\\1000\\project.json', Dim: 0.5 }),
    scene('agents', 'Coding', 'Custom', [], { Style: 'Cyber', GlassCards: true, Dim: 0.6, Placements: [{ Widget: 'clock', X: 80, Y: 32, Width: 640, Height: 400, Scale: 1, AlignX: '', AlignY: '', Tile: false }, { Widget: 'agents', X: 1180, Y: 42, Width: 660, Height: 380, Scale: 1, AlignX: '', AlignY: '', Tile: false }] }),
  ],
  SceneMusic: 'music',
  SceneIdle: 'idle',
  SceneOverride: '',
  WeatherCity: '',
  WeatherLatitude: 0,
  WeatherLongitude: 0,
  WeatherFahrenheit: false,
  LyricOffsetSeconds: 0.1,
  KeepSpotifyPatched: true,
  KeepMouseOff: true,
  IdleAfterPauseSeconds: 20,
  RomanizeMode: 'Off',
  Highlight: 'Lines',
  Display: '',
  LyricFont: '',
  LyricSize: 'M',
  LyricAlign: 'Left',
  HighlightColor: 'White',
  LightsExcluded: '',
  ScreensExcluded: '',
  ShowTrayIcon: true,
  SleepLights: true,
  SleepScreens: true,
  HotkeyLights: 'Ctrl+Alt+L',
  HotkeyScreens: '',
  HotkeyAllOff: 'Ctrl+Alt+O',
  MicGainDb: 0,
  MicHoldDevices: ['SteelSeries Sonar - Microphone (SteelSeries Sonar Virtual Audio Device)'],
  MicHoldPercent: 100,
  SilencedApps: ['Discord'],
  SilencedOutputs: ['SteelSeries Sonar - Microphone (SteelSeries Sonar Virtual Audio Device)'],
  MusicSync: true,
  MusicSyncMode: 'Spectrum',
  MusicSyncFans: true,
  CalibrateWhite: false,
  CaseWhite: [],
  MicLight: { Mode: 'Off', Colour: '#FFFFFF', Brightness: 100, OffWithCase: true, FollowGlitch: true, FollowMusic: true, Warmth: 0, Red: 100, Green: 100, Blue: 100 },
  KeyboardLight: { Mode: 'Off', Effect: 1, Speed: 50, Colour: '#FFFFFF', Brightness: 100, OffWithCase: true, FollowGlitch: true, FollowMusic: true, Warmth: 0, Red: 100, Green: 100, Blue: 100, DimWhite: null },
  WhitePreview: '',
  Backdrop: { Background: 'Plain', MediaPath: '', MediaZoom: 1, MediaFocusX: 0.5, MediaFocusY: 0.5, WallpaperFile: '', Blur: 0, Brightness: 1, Saturation: 1 },
  BackdropMigrated: true,
  TransitionSeconds: 0.75,
  LyricActiveColor: '',
  LyricInactiveColor: '',
  LyricLineSpacing: 1,
  LyricGlow: 0,
  LyricAnimation: 1,
  LyricVisibleLines: 5,
  MusicSyncSensitivity: 1,
  MusicSyncSmoothing: 0.12,
  MusicSyncBrightness: 1,
  MusicSyncColor: 'Default',
  MusicSyncFanIntensity: 1,
  MusicSyncFanStyle: 'Animated',
  MusicSyncFanEffect: 0,
  Ambient: false,
  AmbientDisplay: '',
  AmbientFps: 30,
  AmbientSmoothing: 0.25,
  AmbientSaturation: 1.3,
  AmbientBrightness: 1,
  AmbientBlackBars: true,
  CoverMotion: 1,
  HoverControls: true,
  KeepWindowsOff: true,
  SleepFadeSeconds: 60,
  Favourites: [],
};

const slot = (label: string, defaultWidget: string, patch: Partial<SlotInfo> = {}): SlotInfo => ({ label, default: defaultWidget, weight: 1, fixed: 0, gap: 0, edge: 72, minWidth: 0, line: false, tile: false, ...patch });

const layouts: LayoutInfo[] = [
  { id: 'Lyrics', name: 'Lyrics', scrim: 'Gradient', slots: [slot('Left', 'cover', { weight: 0, fixed: -1, edge: 48, minWidth: 1100 }), slot('Main', 'lyrics', { gap: 52 })] },
  {
    id: 'LyricsSide',
    name: 'Lyrics and side panel',
    scrim: 'Gradient',
    slots: [slot('Left', 'cover', { weight: 0, fixed: -1, edge: 48, minWidth: 1100 }), slot('Main', 'lyrics', { gap: 52 }), slot('Right', 'details', { weight: 0, fixed: 384, gap: 40, edge: 40, minWidth: 1450 })],
  },
  { id: 'NowPlaying', name: 'Now playing', scrim: 'Gradient', slots: [slot('Left', 'cover', { weight: 0, fixed: -1, edge: 48, minWidth: 1100 }), slot('Main', 'details', { gap: 52 })] },
  { id: 'BigClock', name: 'Big clock', scrim: 'Gradient', slots: [slot('Main', 'clock')] },
  { id: 'ClockStats', name: 'Clock and stats', scrim: 'Gradient', slots: [slot('Left', 'clock'), slot('Right', 'pc', { weight: 1.6, gap: 40 })] },
  { id: 'StatsHud', name: 'Stats HUD', scrim: 'Flat', slots: [slot('Time', 'clock', { edge: 38, tile: true }), slot('Stats', 'pc', { weight: 4, edge: 38, tile: true }), slot('Bottom line', 'songline', { line: true })] },
  { id: 'BackgroundOnly', name: 'Background only', scrim: 'None', slots: [] },
];

let caseState: CaseState = {
  available: true,
  lightsOff: false,
  screensOff: false,
  lightDevices: [],
  screenDevices: [
    { id: 'Cooler', name: 'Cooler screen' },
    { id: 'Case', name: '9.2-inch case screen' },
  ],
};


const effects: EffectInfo[] = [
  { Id: 1, Name: 'Rainbow', Colors: [], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 2, Name: 'Rainbow morph', Colors: [], Speed: true, Direction: false, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 3, Name: 'Static colour', Colors: ['#00D7FF'], Speed: false, Direction: false, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 4, Name: 'Breathing', Colors: ['#AA00FF'], Speed: true, Direction: false, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 6, Name: 'Meteor', Colors: ['#00D7FF'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 5, Name: 'Runway', Colors: ['#FF0000', '#00FFAA'], Speed: true, Direction: false, Software: false, Amount: false, DefaultSpeed: 3 },
  { Id: 8, Name: 'Twinkle', Colors: [], Speed: true, Direction: false, Software: false, Amount: false, DefaultSpeed: 3 },
  { Id: 9, Name: 'Colour cycle', Colors: ['#0000FF', '#FF0000', '#FFFF00'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 10, Name: 'Cover cycle', Colors: ['#0000FF', '#FF0000'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 11, Name: 'Wave', Colors: ['#8600FF'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 12, Name: 'Meteor shower', Colors: ['#FF0080', '#0000E3', '#F9F900', '#00EC00'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 16, Name: 'Disco', Colors: ['#FF0000', '#008000', '#0000FF', '#FFFF00'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 21, Name: 'Blow up', Colors: ['#FF0000', '#008000'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 27, Name: 'Heartbeat', Colors: ['#7B0037', '#FF7DFF'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 22, Name: 'Warning', Colors: ['#FFFF00', '#00FFFF'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 29, Name: 'Sea flow', Colors: ['#000D9B', '#FFFFFF'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 30, Name: 'Ripple', Colors: ['#800036', '#00FFFF'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 26, Name: 'Echo', Colors: ['#000000', '#00FFFF'], Speed: true, Direction: true, Software: false, Amount: false, DefaultSpeed: 4 },
  { Id: 1000, Name: 'Glitch', Colors: ['#00D7FF', '#FF00AA', '#FFFFFF'], Speed: true, Direction: true, Software: true, Amount: true, DefaultSpeed: 3 },
];

const baseLayer = [0x29, 0x3a, 0x3b, 0x3c, 0x3d, 0x3e, 0x3f, 0x40, 0x41, 0x42, 0x43, 0x44, 0x45, 0x4c, 0xa8, 0x35, 0x1e, 0x1f, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x2d, 0x2e, 0x2a, 0x4b, 0x2b, 0x14, 0x1a, 0x08, 0x15, 0x17, 0x1c, 0x18, 0x0c, 0x12, 0x13, 0x2f, 0x30, 0x31, 0x4e, 0x39, 0x04, 0x16, 0x07, 0x09, 0x0a, 0x0b, 0x0d, 0x0e, 0x0f, 0x33, 0x34, 0, 0x28, 0, 0xe1, 0, 0x1d, 0x1b, 0x06, 0x19, 0x05, 0x11, 0x10, 0x36, 0x37, 0x38, 0xe5, 0x52, 0, 0xe0, 0xe3, 0xe2, 0, 0, 0, 0x2c, 0, 0, 0, 0x5221, 0xe4, 0x50, 0x51, 0x4f];

let keymaps: SavedKeymap[] = [];
let keyboardState: KeyboardState = {
  highestEffect: 24,
  macroCount: 16,
  macros: [...[104, 105, 0, 1, 2, 224, 1, 1, 6, 1, 3, 224, 0, 1, 4, 53, 48, 48, 124, 0], ...Array(14).fill(0)],
  layers: 4,
  keymap: [...baseLayer, ...baseLayer.map((code) => (code ? 1 : 0)), ...baseLayer, ...baseLayer.map((code) => (code ? 1 : 0))],
  encoders: [0xaa, 0xa9, 0xaa, 0xa9, 0xaa, 0xa9, 0xaa, 0xa9],
};

const lightingDevices = [
  { id: '0', name: 'RAM stick 1' },
  { id: '1', name: 'RAM stick 2' },
  { id: '2', name: 'Graphics card' },
  { id: '3', name: 'ARGB header 1' },
  { id: '4', name: 'ARGB header 2' },
  { id: '5', name: 'ARGB header 3' },
  { id: '00:00:5e:00:53:01', name: 'Wireless fans 1' },
  { id: '00:00:5e:00:53:02', name: 'Wireless fans 2' },
  { id: '00:00:5e:00:53:03', name: 'Wireless fans 3' },
  { id: 'HS2', name: 'HydroShift II cooler' },
];

caseState.lightDevices = lightingDevices;

const effectSetting = (Effect: number, Colors: string[]): EffectSetting => ({ Effect, Colors, Speed: 4, Brightness: 5, Direction: 0, Amount: 3 });

let library: LightingLibrary = {
  profiles: [
    {
      Id: 'p1',
      Name: 'Everyday wave',
      Together: false,
      All: effectSetting(11, ['#8600FF']),
      Devices: lightingDevices.map(({ id }) => ({
        Id: id,
        Included: true,
        Reverse: false,
        Warmth: id === '0' || id === '1' ? 35 : 0,
        Red: id === '2' ? 90 : 100,
        Green: 100,
        Blue: id === '2' ? 120 : 100,
        Effect: id === '0' || id === '1' ? effectSetting(3, ['#FFA040']) : effectSetting(11, ['#8600FF']),
      })),
    },
    {
      Id: 'p2',
      Name: 'Rainbow',
      Together: true,
      All: effectSetting(1, []),
      Devices: lightingDevices.map(({ id }) => ({ Id: id, Included: id !== 'HS2', Reverse: false, Warmth: 0, Red: 100, Green: 100, Blue: 100, Effect: effectSetting(1, []) })),
    },
  ],
  themes: [
    { Id: 't1', Name: 'Lyrics night', Profile: 'p1', ChangesCaseScreen: true, Screen: 'Stagehand', Template: '', Scene: 'music', Cooler: { Look: 'theme', Template: 'Dynamic3' }, Fans: [{ Hub: 'fan-group-1', Pos: 1, Template: 'robot15', Scope: 0, All: true }], Keyboard: { Mode: 'Own', Effect: 4, Speed: 40, Colour: '#9B3DFF', Brightness: 70, FollowGlitch: true, FollowMusic: true }, Mic: { Mode: 'Case', Colour: '#FFFFFF', Brightness: 60, FollowGlitch: true, FollowMusic: true } },
    { Id: 't2', Name: 'L-Connect clock', Profile: 'p2', ChangesCaseScreen: true, Screen: 'L-Connect', Template: 'clock-landscape', Scene: null, Cooler: null, Fans: [], Keyboard: null, Mic: null },
  ],
  activeProfile: 'p1',
  activeTheme: 't1',
};
let screenMode: 'Stagehand' | 'L-Connect' = 'Stagehand';
let nextId = 3;
const replaceIn = <T extends { Id: string }>(list: T[], item: T) => (list.some((entry) => entry.Id === item.Id) ? list.map((entry) => (entry.Id === item.Id ? item : entry)) : [...list, item]);
const trigger = (Type: AutomationRule['Triggers'][number]['Type'], patch: Partial<AutomationRule['Triggers'][number]> = {}) => ({ Type, Start: '22:00', End: '07:00', App: '', Number: 10, ...patch });
let rules: AutomationRule[] = [
  { Id: 'valorant', Name: 'When Valorant runs', Enabled: true, Match: 'All', Triggers: [trigger('appRunning', { App: 'VALORANT-Win64-Shipping' })], Actions: [{ Type: 'scene', Value: 'game' }, { Type: 'colour', Value: '#FF2D2D' }] },
  { Id: 'night', Name: 'Night mode', Enabled: true, Match: 'All', Triggers: [trigger('time', { Start: '01:00', End: '09:00' })], Actions: [{ Type: 'lightsOff', Value: '' }, { Type: 'screensOff', Value: '' }] },
  { Id: 'heat', Name: 'Heat alert', Enabled: false, Match: 'All', Triggers: [trigger('gpuHot', { Number: 85 })], Actions: [{ Type: 'pulseRed', Value: '' }] },
  { Id: 'game', Name: 'Game mode', Enabled: true, Match: 'All', Triggers: [trigger('game')], Actions: [{ Type: 'scene', Value: 'game' }, { Type: 'colour', Value: '#9B3DFF' }] },
];
const art = (width: number, height: number, hue: number) => ({
  url: `data:image/svg+xml,${encodeURIComponent(`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${width} ${height}"><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="hsl(${hue},70%,45%)"/><stop offset="1" stop-color="hsl(${hue + 90},70%,18%)"/></linearGradient></defs><rect width="${width}" height="${height}" fill="url(#g)"/><circle cx="${width / 2}" cy="${height / 2}" r="${Math.min(width, height) / 4}" fill="none" stroke="white" stroke-opacity=".5" stroke-width="${Math.min(width, height) / 40}"/></svg>`)}`,
  video: false,
});

const template = (id: string, hue: number, scope = 0, type = 1, landscape = false): ScreenTemplate => ({
  id,
  preview: art(scope === 0 ? 400 : landscape ? 400 * (scope + 1) : 400, scope === 0 ? 400 : landscape ? 400 : 400 * (scope + 1), hue).url,
  scope,
  type,
  landscape,
});

const templateLists: Record<TemplateKind, ScreenTemplate[]> = {
  fan: [
    template('400×400', 200, 0, 0),
    template('gold-cpu', 40, 0, 0),
    template('wireless compute12', 160, 0, 0),
    template('time16', 280, 0, 2),
    template('Clock5', 320, 0, 0),
    template('Flower-Time13', 330, 0, 2),
    ...['black-faceA1', 'black-faceB4', 'animal12', 'robot15', 'girl13', 'farm14', 'emotion11'].map((id, index) => template(id, index * 50, 0, 1)),
    template('20261120-5e1c4c2a', 10, 0, 3),
    template('surf224', 190, 1, 1, true),
    template('surfH224', 210, 1, 1, false),
    template('planet34', 250, 2, 1, true),
    template('planetH38', 270, 2, 1, false),
  ],
  startup: Array.from({ length: 12 }, (_, index) => template(String(index), index * 30, 0, 0)),
  cooler2d: ['fullscreen_default', '68001', '68002', '68003', '68004', '20261109-c6597023-eba4-452c-9cf4-d1a7a800c2ee'].map((id, index) => ({ ...template(id, index * 55), preview: art(2288, 1080, index * 55).url })),
  cooler3d: ['3D4fish', '3D1Wave', '3D6robot', '3DFlower', '3D9tech', '3D3Cyberpunk'].map((id, index) => ({ ...template(id, index * 55 + 20), preview: art(300, 182, index * 55 + 20).url })),
  theme: ['Dynamic3', 'Dynamic1', 'static1', 'Static880-3', 'Dynamic752-4', 'Dynamic1392-2', 'Static1392-5', 'Dynamic880-9'].map((id, index) => ({ ...template(id, index * 40 + 5, 0, id.toLowerCase().startsWith('dynamic') ? 1 : 0), preview: art(2288, 1080, index * 40 + 5).url })),
};

let screens: ScreensState = {
  fans: [{ hubId: 'fan-group-1', name: 'TL FX LCD', brightness: 50, restoreLevel: 50, rotation: 0, screens: [{ pos: 1, preview: art(400, 400, 200) }, { pos: 2, preview: art(400, 400, 200) }] }],
  cooler: { on: true, brightness: 100, offlineClock: false, tubeOrientation: 0, split: 0, look: '2d', template2d: '20261109-c6597023-eba4-452c-9cf4-d1a7a800c2ee', template3d: '3D4fish', themeInfoId: 'Dynamic3', preview: art(2288, 1080, 275), overlay: null, screensaver: { mode: 'video', interval: 60, seconds: 60 } },
};
const changeCooler = (patch: Partial<CoolerScreen>) => (screens = { ...screens, cooler: { ...screens.cooler!, ...patch } });
const coolerWidgetsArt = (colour: string) =>
  `data:image/svg+xml,${encodeURIComponent(`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 2288 1080"><g fill="none" stroke="${colour}" stroke-width="10"><circle cx="420" cy="330" r="200"/><rect x="60" y="760" width="770" height="140" rx="20"/><rect x="1270" y="540" width="670" height="360"/></g><g fill="${colour}" font-family="sans-serif" font-size="120"><text x="300" y="370">18:16</text><text x="100" y="870" font-size="80">CPU Load 10%</text></g></svg>`)}`;
const changeFan = (hubId: string, patch: Partial<ScreensState['fans'][number]>) => (screens = { ...screens, fans: screens.fans.map((fan) => (fan.hubId === hubId ? { ...fan, ...patch } : fan)) });
const showOnFan = (hubId: string, positions: number[], id: string) => {
  const look = templateLists.fan.find((item) => item.id === id) ?? templateLists.startup[0]!;
  return changeFan(hubId, { screens: screens.fans.find((fan) => fan.hubId === hubId)!.screens.map((screen) => (positions.includes(screen.pos) ? { ...screen, preview: { url: look.preview!, video: false } } : screen)) });
};

const runningApps = ['chrome', 'Code', 'Spotify', 'VALORANT-Win64-Shipping', 'steam'];
let sleep: SleepState = { until: null };
let nudge = 0;
let position = 42;
let playing = true;
let shuffle = false;
let repeat: 'None' | 'Track' | 'List' = 'None';
let volume = 0.65;
let liked = false;
const upNext = [
  { title: 'Gunjou', artist: 'YOASOBI', cover: '' },
  { title: 'Yoru ni Kakeru', artist: 'YOASOBI', cover: '' },
  { title: 'Kaibutsu', artist: 'YOASOBI', cover: '' },
];
const listeners = new Map<string, Set<(data: unknown) => void>>();

function emit<K extends keyof HostEvents>(event: K, data: HostEvents[K]) {
  listeners.get(event)?.forEach((listener) => listener(data));
}

setInterval(() => {
  if (playing) position = (position + 1) % 214;
  emit('nowPlaying', {
    title: 'Idol',
    artist: 'YOASOBI',
    album: 'Idol',
    durationSeconds: 214,
    positionSeconds: position,
    playing,
    shuffle,
    repeat,
    volume,
    spotify: { liked, queue: upNext },
    artwork: null,
    lyrics: 'Words',
    lyricsSource: 'Spicy Lyrics',
    nudgeSeconds: nudge,
  });
  emit('pc', {
    CpuName: 'Intel Core Ultra 9 285K',
    CpuLoad: 12 + Math.random() * 8,
    CpuClockGhz: 5.2,
    GpuName: 'NVIDIA GeForce RTX 5080',
    GpuTemperature: 54,
    GpuLoad: 31,
    GpuPowerWatts: 118,
    GpuFanPercent: 34,
    VramUsedGb: 4.2,
    VramTotalGb: 16,
    RamUsedGb: 21.4,
    RamTotalGb: 64,
  });
  emit('sleep', sleep);
  emit('automations', { Active: rules.filter((rule) => rule.Enabled && ['valorant', 'game'].includes(rule.Id)).map((rule) => rule.Id), Covered: rules.some((rule) => rule.Enabled && rule.Id === 'valorant') ? ['game'] : [] });
}, 1000);

const handlers: { [M in keyof HostMethods]: (params: HostMethods[M][0]) => HostMethods[M][1] } = {
  'state.get': () => ({
    settings: { ...settings },
    app: {
      version: '0.5.0',
      startWithWindows: true,
      displays: [{ id: '\\\\.\\DISPLAY9', label: 'DISPLAY9 · 1920 × 464' }],
      fonts: ['Inter', 'Segoe UI', 'Segoe UI Variable Display', 'Yu Gothic UI'],
      layouts,
      widgets: [
        { id: 'lyrics', label: 'Lyrics' },
        { id: 'cover', label: 'Cover art and title' },
        { id: 'details', label: 'Song details' },
        { id: 'songline', label: 'Song and current line' },
        { id: 'clock', label: 'Clock and date' },
        { id: 'pc', label: 'PC stats' },
        { id: 'network', label: 'Network' },
        { id: 'weather', label: 'Weather' },
      { id: 'agents', label: 'Coding agents' },
      { id: 'fps', label: 'FPS' },
      { id: 'drives', label: 'Drives' },
      ],
      lyricsScreen: { name: 'DISPLAY9', width: 1920, height: 464 },
      gpuName: 'NVIDIA GeForce RTX 5080',
      hotGpuTemperature: 85,
      micGainDb: 0,
      hasMic: true,
      micLights: true,
      keyboard: true,
      fpsAllowed: false,
    },
  }),
  'settings.set': (patch) => Object.assign(settings, patch) && { ...settings },
  'startup.set': ({ enabled }) => enabled,
  'pc.watch': () => undefined,
  'ambient.preview': () => {
    const phase = Date.now() / 1500;
    const strip = (count: number, offset: number) => Array.from({ length: count }, (_, index) => `hsl(${Math.round((phase * 40 + index * 18 + offset) % 360)} 70% 50%)`);
    return {
      monitors: [
        { id: '\\\\.\\DISPLAY1', label: 'DISPLAY1 · 2560 × 1440 · main', primary: true },
        { id: '\\\\.\\DISPLAY2', label: 'DISPLAY2 · 1920 × 1080', primary: false },
      ],
      available: true,
      top: strip(12, 0),
      bottom: strip(12, 120),
      left: strip(8, 240),
      right: strip(8, 60),
      bars: { x: 0, y: 0.1, width: 1, height: 0.8 },
    };
  },
  'case.get': () => caseState,
  'case.setLights': ({ on }) => (caseState = { ...caseState, lightsOff: !on }),
  'case.setScreens': ({ on }) => (caseState = { ...caseState, screensOff: !on }),
  'lighting.get': () => ({
    ...library,
    available: true,
    effects,
    devices: lightingDevices,
    screen: screenMode === 'L-Connect' ? { mode: screenMode, current: 'clock-landscape', templates: [{ id: 'clock-landscape', landscape: true }, { id: 'sysinfo-landscape', landscape: true }, { id: 'photo-portrait', landscape: false }] } : { mode: screenMode, current: null, templates: null },
  }),
  'lighting.profile.create': ({ name, copyFrom }) => {
    const source = library.profiles.find((profile) => profile.Id === copyFrom);
    const profile = {
      ...(source ? structuredClone(source) : { Together: true, All: effectSetting(1, []), Devices: lightingDevices.map(({ id }) => ({ Id: id, Included: true, Reverse: false, Warmth: 0, Red: 100, Green: 100, Blue: 100, Effect: effectSetting(1, []) })) }),
      Id: `p${nextId++}`,
      Name: name,
    };
    return (library = { ...library, profiles: [...library.profiles, profile], activeProfile: profile.Id });
  },
  'lighting.profile.save': ({ profile }) => (library = { ...library, profiles: replaceIn(library.profiles, profile) }),
  'lighting.profile.apply': ({ id }) => (library = { ...library, activeProfile: id }),
  'lighting.profile.delete': ({ id }) =>
    (library = {
      ...library,
      profiles: library.profiles.filter((profile) => profile.Id !== id),
      themes: library.themes.map((theme) => (theme.Profile === id ? { ...theme, Profile: '' } : theme)),
      activeProfile: library.activeProfile === id ? '' : library.activeProfile,
    }),
  'lighting.theme.save': ({ theme }) => (library = { ...library, themes: replaceIn(library.themes, theme.Id ? theme : { ...theme, Id: `t${nextId++}` }) }),
  'lighting.theme.apply': ({ id }) => {
    const theme = library.themes.find((candidate) => candidate.Id === id)!;
    if (theme.ChangesCaseScreen) screenMode = theme.Screen;
    if (theme.Cooler) emit('themeStep', 'Changing the cooler screen…');
    return (library = { ...library, activeTheme: id, activeProfile: theme.Profile || library.activeProfile });
  },
  'lighting.theme.snapshot': () => ({
    Id: '',
    Name: '',
    Profile: library.activeProfile,
    ChangesCaseScreen: true,
    Screen: screenMode,
    Template: screenMode === 'L-Connect' ? 'clock-landscape' : '',
    Scene: settings.SceneOverride,
    Cooler: { Look: screens.cooler!.look, Template: screens.cooler!.look === '2d' ? screens.cooler!.template2d : screens.cooler!.look === '3d' ? screens.cooler!.template3d : screens.cooler!.themeInfoId },
    Fans: [],
    Keyboard: settings.KeyboardLight.Mode === 'Off' ? null : { Mode: settings.KeyboardLight.Mode, Effect: settings.KeyboardLight.Effect, Speed: settings.KeyboardLight.Speed, Colour: settings.KeyboardLight.Colour, Brightness: settings.KeyboardLight.Brightness, FollowGlitch: settings.KeyboardLight.FollowGlitch, FollowMusic: settings.KeyboardLight.FollowMusic },
    Mic: settings.MicLight.Mode === 'Off' ? null : { Mode: settings.MicLight.Mode, Colour: settings.MicLight.Colour, Brightness: settings.MicLight.Brightness, FollowGlitch: settings.MicLight.FollowGlitch, FollowMusic: settings.MicLight.FollowMusic },
  }),
  'lighting.theme.delete': ({ id }) => (library = { ...library, themes: library.themes.filter((theme) => theme.Id !== id), activeTheme: library.activeTheme === id ? '' : library.activeTheme }),
  'screens.get': () => screens,
  'screens.templates': ({ kind }) => templateLists[kind],
  'screens.fan.brightness': ({ hubId, level }) => {
    const fan = screens.fans.find((candidate) => candidate.hubId === hubId)!;
    return changeFan(hubId, { brightness: level, restoreLevel: level === 0 && fan.brightness > 0 ? fan.brightness : fan.restoreLevel });
  },
  'screens.fan.rotation': ({ hubId, rotation }) => changeFan(hubId, { rotation }),
  'screens.fan.template': ({ hubId, pos, id, scope, all }) => showOnFan(hubId, scope > 0 || all ? screens.fans.find((fan) => fan.hubId === hubId)!.screens.map((screen) => screen.pos) : [pos], id),
  'screens.fan.startup': () => screens,
  'screens.cooler.set': (patch) => changeCooler(patch),
  'screens.cooler.apply': ({ kind, id }) =>
    changeCooler(
      kind === '2d'
        ? { look: '2d', template2d: id, preview: art(2288, 1080, 60), overlay: null }
        : kind === '3d'
          ? { look: '3d', template3d: id, preview: art(2288, 1080, 150), overlay: null }
          : { look: 'theme', themeInfoId: id, preview: art(2288, 1080, 300), overlay: coolerWidgetsArt('#ffffff') },
    ),
  'screens.background': ({ hubId, pos }) => changeFan(hubId, { screens: screens.fans[0]!.screens.map((screen) => (screen.pos === pos ? { ...screen, preview: art(400, 400, 120) } : screen)) }),
  'screens.cooler.screensaver': (screensaver) => changeCooler({ screensaver }),
  'sleep.start': ({ minutes }) => (sleep = { until: new Date(Date.now() + minutes * 60000).toISOString() }),
  'sleep.cancel': () => (sleep = { until: null }),
  'sync.nudge': ({ step }) => (nudge = Math.round((nudge + step) * 10) / 10),
  'media.control': ({ action }) => {
    if (action === 'playPause') playing = !playing;
    if (action === 'shuffle') shuffle = !shuffle;
    if (action === 'repeat') repeat = repeat === 'None' ? 'List' : repeat === 'List' ? 'Track' : 'None';
  },
  'media.seek': ({ seconds }) => void (position = Math.round(seconds)),
  'media.volume': ({ level }) => void (volume = level),
  'spotify.like': (params) => void (liked = params.liked),
  'background.choose': () => 'C:\\Users\\you\\Pictures\\background.mp4',
  'scene.apply': ({ id }) => {
    settings.SceneOverride = id;
    return { ...settings };
  },
  'rules.get': () => rules,
  'rules.save': ({ rule }) => (rules = rule.Id ? rules.map((existing) => (existing.Id === rule.Id ? rule : existing)) : [...rules, { ...rule, Id: `r${nextId++}` }]),
  'rules.delete': ({ id }) => (rules = rules.filter((rule) => rule.Id !== id)),
  'rules.reorder': ({ ids }) => (rules = ids.map((id) => rules.find((rule) => rule.Id === id)!)),
  'apps.running': () => runningApps,
  'audio.get': () => ({
    microphones: ['Microphone (fifine AM8 Pro)', 'SteelSeries Sonar - Microphone (SteelSeries Sonar Virtual Audio Device)'],
    outputs: ['Speakers (Creative Pebble Pro)', 'SteelSeries Sonar - Gaming (SteelSeries Sonar Virtual Audio Device)', 'SteelSeries Sonar - Microphone (SteelSeries Sonar Virtual Audio Device)'],
    apps: ['chrome', 'Discord', 'Spotify'],
  }),
  'wallpaper.list': () => ({
    available: true,
    items: ['Cyan Matrix', 'Zoro (Black and White)', 'Gold Sparkle Nebula', 'Neon Sunset', 'Retro Rain', 'Deep Space', 'Audio Bars', 'Pixel Beach'].map((title, index) => ({
      file: `G:\\Steam\\431960\\${1000 + index}\\project.json`,
      title,
      type: index % 3 === 0 ? 'video' : 'scene',
      preview: `data:image/svg+xml,${encodeURIComponent(`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 9"><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="hsl(${index * 47},70%,45%)"/><stop offset="1" stop-color="hsl(${index * 47 + 90},70%,20%)"/></linearGradient></defs><rect width="16" height="9" fill="url(#g)"/></svg>`)}`,
    })),
  }),
  'weather.search': ({ query }) => [
    { label: `${query}, Egypt`, latitude: 30.04, longitude: 31.24 },
    { label: `${query}, Nevada, United States`, latitude: 36.17, longitude: -115.14 },
  ],
  'hotkey.set': ({ name, ctrl, alt, shift, keyCode }) => {
    const parts = [ctrl && 'Ctrl', alt && 'Alt', shift && 'Shift', String.fromCharCode(keyCode)].filter(Boolean);
    settings[`Hotkey${name}`] = parts.join('+');
    return { ...settings };
  },
  'hotkey.clear': ({ name }) => {
    settings[`Hotkey${name}`] = '';
    return { ...settings };
  },
  'preview.place': () => undefined,
  'app.stop': () => undefined,
  'app.open': ({ url }) => void window.open(url),
  'diagnostics.get': () => ({
    version: '1.4.0',
    checks: [
      { id: 'openrgb', label: 'OpenRGB', ok: true, detail: '6 devices' },
      { id: 'lconnect', label: 'L-Connect 3', ok: true, detail: 'Running' },
      { id: 'keyboard', label: 'Keyboard', ok: true, detail: 'Connected by cable' },
      { id: 'mic', label: 'Microphone', ok: false, detail: 'Not found' },
      { id: 'spicetify', label: 'Spicetify', ok: true, detail: 'Spotify 1.3.14.3042 patched' },
    ],
    agent: { running: true, uptimeSeconds: 7385, version: '1.4.0' },
    errors: ['2026-12-09 08:41:12 case lighting: The operation was canceled.'],
    log: ['2026-12-09 08:40:02 case lighting: restored', '2026-12-09 08:41:12 case lighting: The operation was canceled.'],
  }),
  'diagnostics.openLogFolder': () => undefined,
  'spicetify.repair': () => ({ ok: true, detail: 'Spotify 1.3.14.3042 patched' }),
  'fps.allow': () => true,
  'update.check': () => ({ current: '1.4.0', latest: '1.5.0', available: true, releaseUrl: 'https://github.com/Project-Graphite/stagehand/releases/tag/v1.5.0', downloadUrl: 'https://github.com/Project-Graphite/stagehand/releases/download/v1.5.0/Stagehand-Setup.exe', checkedAt: new Date().toISOString(), offline: false }),
  'keyboard.get': () => keyboardState,
  'keyboard.macros.save': ({ macros }) => macros,
  'lighting.preview': () => true,
  'keyboard.preview': () => undefined,
  'keyboard.key.set': ({ layer, row, column, keycode }) => (keyboardState.keymap[layer * 90 + row * 15 + column] = keycode),
  'keyboard.encoder.set': ({ layer, encoder, clockwise, keycode }) => (keyboardState.encoders![(layer + encoder) * 2 + (clockwise ? 1 : 0)] = keycode),
  'keyboard.pressed': () => keyboardState.keymap.slice(0, 90).map((_, index) => index === 33 || index === 34),
  'keyboard.backup.save': () => true,
  'keyboard.backup.load': () => keyboardState,
  'keymaps.get': () => keymaps,
  'keymaps.save': ({ name }) => (keymaps = [...keymaps, { Id: `k${nextId++}`, Name: name, Saved: new Date().toISOString(), Keymap: [...keyboardState.keymap], Encoders: keyboardState.encoders && [...keyboardState.encoders] }]),
  'keymaps.add': ({ name, keymap, encoders }) => (keymaps = [...keymaps, { Id: `k${nextId++}`, Name: name, Saved: new Date().toISOString(), Keymap: keymap, Encoders: encoders }]),
  'keymaps.rename': ({ id, name }) => (keymaps = keymaps.map((saved) => (saved.Id === id ? { ...saved, Name: name } : saved))),
  'keymaps.delete': ({ id }) => (keymaps = keymaps.filter((saved) => saved.Id !== id)),
  'keymaps.apply': ({ id }) => {
    const saved = keymaps.find((candidate) => candidate.Id === id)!;
    for (let step = 1; step <= 10; step++) setTimeout(() => emit('keymapProgress', step / 10), step * 120);
    return (keyboardState = { ...keyboardState, keymap: [...saved.Keymap], encoders: saved.Encoders && [...saved.Encoders] });
  },
  'dialog.openText': () => null,
  'dialog.saveText': () => true,
  'backup.export': () => true,
  'backup.open': () => ({
    name: 'Stagehand backup 2026-12-01.zip',
    created: '2026-12-01T09:30:00Z',
    parts: [
      { id: 'settings', label: 'Settings and scenes', changes: [{ area: 'Values', added: [], removed: [], changed: ['LyricFont', 'Display'] }, { area: 'Scenes', added: ['Focus'], removed: [], changed: ['Music'] }] },
      { id: 'lighting', label: 'Lighting profiles and themes', changes: [{ area: 'Themes', added: [], removed: ['Old theme'], changed: [] }] },
      { id: 'rules', label: 'Automation rules', changes: [] },
    ],
  }),
  'backup.restore': () => undefined,
  'mic.lightMode.get': () => 12,
  'mic.lightMode.set': ({ mode }) => mode,
  'white.calibration': () => [
    { Id: '0', Warmth: -40, Red: 55, Green: 40, Blue: 200 },
    { Id: '1', Warmth: -40, Red: 55, Green: 40, Blue: 200 },
    { Id: '2', Warmth: -75, Red: 65, Green: 85, Blue: 175 },
  ],
};

export const mockHost: Host = {
  call: (method, ...params) =>
    new Promise((resolve) => setTimeout(() => resolve((handlers[method] as (p: unknown) => never)(params[0])), 60)),
  on(event, listener) {
    const set = listeners.get(event) ?? new Set();
    listeners.set(event, set);
    set.add(listener as (data: unknown) => void);
    return () => set.delete(listener as (data: unknown) => void);
  },
  mediaUrl: () => '',
};
