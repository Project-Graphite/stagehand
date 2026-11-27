import type { AutomationRule, CaseState, Scene, EffectInfo, EffectSetting, Host, HostEvents, HostMethods, LightingLibrary, Settings, SleepState } from './bridge.ts';

const scene = (Id: string, Name: string, Layout: string, Widgets: string[], patch: Partial<Scene> = {}): Scene => ({
  Id,
  Name,
  Background: 'Plain',
  MediaPath: '',
  MediaZoom: 1,
  MediaFocusX: 0.5,
  MediaFocusY: 0.5,
  WallpaperFile: '',
  Layout,
  Widgets,
  Visualizer: 'Off',
  Dim: 1,
  ...patch,
});

const settings: Settings = {
  Scenes: [
    scene('music', 'Music', 'LyricsSide', ['cover', 'lyrics', 'details'], { Background: 'Cover', Visualizer: 'Bars' }),
    scene('idle', 'Idle', 'BackgroundOnly', [], { Dim: 0 }),
    scene('game', 'Gaming', 'StatsHud', ['clock', 'pc', 'songline']),
    scene('clock', 'Big clock', 'BigClock', ['clock'], { Dim: 0 }),
    scene('clock-stats', 'Clock and stats', 'ClockStats', ['clock', 'pc'], { Dim: 0 }),
    scene('weather', 'Weather', 'ClockStats', ['clock', 'weather'], { Background: 'Wallpaper', WallpaperFile: 'G:\\Steam\\431960\\1000\\project.json', Dim: 0.5 }),
  ],
  SceneMusic: 'music',
  SceneIdle: 'idle',
  SceneOverride: '',
  WeatherCity: '',
  WeatherLatitude: 0,
  WeatherLongitude: 0,
  WeatherFahrenheit: false,
  LyricOffsetSeconds: 0.1,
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
  MicGainDb: 0,
  MusicSync: true,
  MusicSyncMode: 'Spectrum',
  MusicSyncFans: true,
};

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
  { Id: 1, Name: 'Rainbow', Colors: [], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 2, Name: 'Rainbow morph', Colors: [], Speed: true, Direction: false, DefaultSpeed: 4 },
  { Id: 3, Name: 'Static colour', Colors: ['#00D7FF'], Speed: false, Direction: false, DefaultSpeed: 4 },
  { Id: 4, Name: 'Breathing', Colors: ['#AA00FF'], Speed: true, Direction: false, DefaultSpeed: 4 },
  { Id: 6, Name: 'Meteor', Colors: ['#00D7FF'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 5, Name: 'Runway', Colors: ['#FF0000', '#00FFAA'], Speed: true, Direction: false, DefaultSpeed: 3 },
  { Id: 8, Name: 'Twinkle', Colors: [], Speed: true, Direction: false, DefaultSpeed: 3 },
  { Id: 9, Name: 'Colour cycle', Colors: ['#0000FF', '#FF0000', '#FFFF00'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 10, Name: 'Cover cycle', Colors: ['#0000FF', '#FF0000'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 11, Name: 'Wave', Colors: ['#8600FF'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 12, Name: 'Meteor shower', Colors: ['#FF0080', '#0000E3', '#F9F900', '#00EC00'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 16, Name: 'Disco', Colors: ['#FF0000', '#008000', '#0000FF', '#FFFF00'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 21, Name: 'Blow up', Colors: ['#FF0000', '#008000'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 27, Name: 'Heartbeat', Colors: ['#7B0037', '#FF7DFF'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 22, Name: 'Warning', Colors: ['#FFFF00', '#00FFFF'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 29, Name: 'Sea flow', Colors: ['#000D9B', '#FFFFFF'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 30, Name: 'Ripple', Colors: ['#800036', '#00FFFF'], Speed: true, Direction: true, DefaultSpeed: 4 },
  { Id: 26, Name: 'Echo', Colors: ['#000000', '#00FFFF'], Speed: true, Direction: true, DefaultSpeed: 4 },
];

const lightingDevices = [
  { id: '0', name: 'RAM stick 1' },
  { id: '1', name: 'RAM stick 2' },
  { id: '2', name: 'Graphics card' },
  { id: '3', name: 'ARGB header 1' },
  { id: '4', name: 'ARGB header 2' },
  { id: '5', name: 'ARGB header 3' },
  { id: '3a:5d:13:50:6c:e1', name: 'Wireless fans 1' },
  { id: '6b:35:07:f5:17:e1', name: 'Wireless fans 2' },
  { id: '19:18:e3:e5:66:e1', name: 'Wireless fans 3' },
  { id: 'HS2', name: 'HydroShift II cooler' },
];

caseState.lightDevices = lightingDevices;

const effectSetting = (Effect: number, Colors: string[]): EffectSetting => ({ Effect, Colors, Speed: 4, Brightness: 5, Direction: 0 });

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
        Effect: id === '0' || id === '1' ? effectSetting(3, ['#FFA040']) : effectSetting(11, ['#8600FF']),
      })),
    },
    {
      Id: 'p2',
      Name: 'Rainbow',
      Together: true,
      All: effectSetting(1, []),
      Devices: lightingDevices.map(({ id }) => ({ Id: id, Included: id !== 'HS2', Reverse: false, Warmth: 0, Effect: effectSetting(1, []) })),
    },
  ],
  themes: [
    { Id: 't1', Name: 'Lyrics night', Profile: 'p1', Screen: 'Stagehand', Template: '' },
    { Id: 't2', Name: 'L-Connect clock', Profile: 'p2', Screen: 'L-Connect', Template: 'clock-landscape' },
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
    lyrics: 'Synced',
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
      layouts: [
        { id: 'Lyrics', name: 'Lyrics', slots: [{ label: 'Left', default: 'cover', weight: 0, fixed: -1, line: false }, { label: 'Main', default: 'lyrics', weight: 1, fixed: 0, line: false }] },
        { id: 'LyricsSide', name: 'Lyrics and side panel', slots: [{ label: 'Left', default: 'cover', weight: 0, fixed: -1, line: false }, { label: 'Main', default: 'lyrics', weight: 1, fixed: 0, line: false }, { label: 'Right', default: 'details', weight: 0, fixed: 384, line: false }] },
        { id: 'NowPlaying', name: 'Now playing', slots: [{ label: 'Left', default: 'cover', weight: 0, fixed: -1, line: false }, { label: 'Main', default: 'details', weight: 1, fixed: 0, line: false }] },
        { id: 'BigClock', name: 'Big clock', slots: [{ label: 'Main', default: 'clock', weight: 1, fixed: 0, line: false }] },
        { id: 'ClockStats', name: 'Clock and stats', slots: [{ label: 'Left', default: 'clock', weight: 1, fixed: 0, line: false }, { label: 'Right', default: 'pc', weight: 1.6, fixed: 0, line: false }] },
        { id: 'StatsHud', name: 'Stats HUD', slots: [{ label: 'Time', default: 'clock', weight: 1, fixed: 0, line: false }, { label: 'Stats', default: 'pc', weight: 4, fixed: 0, line: false }, { label: 'Bottom line', default: 'songline', weight: 1, fixed: 0, line: true }] },
        { id: 'BackgroundOnly', name: 'Background only', slots: [] },
      ],
      widgets: [
        { id: 'lyrics', label: 'Lyrics' },
        { id: 'cover', label: 'Cover art and title' },
        { id: 'details', label: 'Song details' },
        { id: 'songline', label: 'Song and current line' },
        { id: 'clock', label: 'Clock and date' },
        { id: 'pc', label: 'PC stats' },
        { id: 'weather', label: 'Weather' },
      ],
      lyricsScreen: { name: 'DISPLAY9', width: 1920, height: 464 },
      gpuName: 'NVIDIA GeForce RTX 5080',
      hotGpuTemperature: 85,
      micGainDb: 0,
      hasMic: true,
    },
  }),
  'settings.set': (patch) => Object.assign(settings, patch) && { ...settings },
  'startup.set': ({ enabled }) => enabled,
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
      ...(source ? structuredClone(source) : { Together: true, All: effectSetting(1, []), Devices: lightingDevices.map(({ id }) => ({ Id: id, Included: true, Reverse: false, Warmth: 0, Effect: effectSetting(1, []) })) }),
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
    screenMode = theme.Screen;
    return (library = { ...library, activeTheme: id, activeProfile: theme.Profile || library.activeProfile });
  },
  'lighting.theme.delete': ({ id }) => (library = { ...library, themes: library.themes.filter((theme) => theme.Id !== id), activeTheme: library.activeTheme === id ? '' : library.activeTheme }),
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
