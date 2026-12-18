import type { IconName } from '../components/ui/index.ts';
import type { AppInfo, LayoutInfo, Scene, SceneOptions, Settings, SlotInfo, WidgetPlacement } from '../bridge/bridge.ts';

const defaultSceneOptions: SceneOptions = {
  ClockHour24: true,
  ClockSeconds: false,
  ClockDate: true,
  ClockDateStyle: 'Full',
  ClockWeight: 'Light',
  PcCpu: true,
  PcGpu: true,
  PcVram: true,
  PcRam: true,
  PcStyle: 'Auto',
  PcDetails: true,
  PcHistory: true,
  NetworkDown: true,
  NetworkUp: true,
  NetworkPing: true,
  NetworkHistory: true,
  CoverRadius: 18,
  CoverShadow: true,
  CoverTitle: true,
  CoverArtist: true,
  DetailsProgress: true,
  DetailsAlbum: true,
  DetailsTrack: true,
  WeatherCondition: true,
  WeatherRange: true,
  WeatherHourly: true,
  AgentsClaude: true,
  AgentsCodex: true,
  FpsLows: true,
  FpsFrameTime: true,
  FpsHistory: true,
  DrivesSpeed: true,
};

export const blankScene = (patch: Partial<Scene>): Scene => ({
  Id: '',
  Name: '',
  UseSharedBackground: true,
  Background: 'Plain',
  MediaPath: '',
  MediaZoom: 1,
  MediaFocusX: 0.5,
  MediaFocusY: 0.5,
  WallpaperFile: '',
  Blur: 0,
  Brightness: 1,
  Saturation: 1,
  LyricSize: 'Inherit',
  Layout: 'Lyrics',
  Widgets: [],
  Placements: [],
  Scrim: 'Gradient',
  Visualizer: 'Off',
  VisualizerColor: '',
  VisualizerOpacity: 1,
  VisualizerHeight: 1,
  VisualizerPosition: 'Bottom',
  Dim: 1,
  Accent: '',
  TextColor: '',
  MirrorLighting: false,
  MirrorGlitch: true,
  MirrorMusic: true,
  MirrorIntensity: 0.35,
  MirrorLayer: 'Behind',
  Style: 'Default',
  GlassCards: false,
  Options: { ...defaultSceneOptions },
  ...patch,
});

export const widgetIcons: Record<string, IconName> = {
  lyrics: 'type',
  cover: 'disc',
  details: 'info',
  songline: 'music',
  clock: 'clock',
  pc: 'cpu',
  network: 'wifi',
  weather: 'cloud',
  agents: 'terminal',
  fps: 'gauge',
  drives: 'drive',
};

export const baseWidth = 1920;
export const baseHeight = 464;

export function designSize(screen: AppInfo['lyricsScreen']) {
  const width = screen?.width ?? baseWidth;
  const height = screen?.height ?? baseHeight;
  const scale = Math.min(width / baseWidth, height / baseHeight);
  return { width: Math.round(width / scale), height: Math.round(height / scale) };
}

type Box = Pick<WidgetPlacement, 'X' | 'Y' | 'Width' | 'Height'>;

const placement = (Widget: string, box: Box, patch: Partial<WidgetPlacement> = {}): WidgetPlacement => ({ Widget, ...box, Scale: 1, AlignX: '', AlignY: '', Tile: false, ...patch });

function arrange(layout: LayoutInfo, widgets: string[], width: number, height: number): WidgetPlacement[] {
  const slots = layout.slots;
  const shown = slots.map((slot, index) => (widgets[index] && width >= slot.minWidth ? index : -1)).filter((index) => index >= 0);
  const hasLine = shown.some((index) => slots[index]!.line);
  const rowTop = hasLine ? 30 : 0;
  const rowHeight = hasLine ? height - 110 : height;
  const art = Math.max(220, Math.min(560, height - 112));
  const size = (slot: SlotInfo) => (slot.fixed < 0 ? art : slot.fixed);
  const boxes = new Map<number, Box>();
  const row = shown.filter((index) => !slots[index]!.line);
  if (row.length > 0) {
    const specs = row.map((index) => slots[index]!);
    const weights = specs.filter((spec) => spec.fixed === 0).reduce((sum, spec) => sum + spec.weight, 0);
    const free = Math.max(0, width - specs[0]!.edge - specs[specs.length - 1]!.edge - specs.slice(1).reduce((sum, spec) => sum + spec.gap, 0) - specs.reduce((sum, spec) => sum + size(spec), 0));
    let x = specs[0]!.edge;
    row.forEach((index, position) => {
      const spec = specs[position]!;
      if (position > 0) x += spec.gap;
      const slotWidth = spec.fixed === 0 ? (free * spec.weight) / weights : size(spec);
      boxes.set(index, { X: x, Y: rowTop, Width: slotWidth, Height: rowHeight });
      x += slotWidth;
    });
  }
  shown.filter((index) => slots[index]!.line).forEach((index) => boxes.set(index, { X: 38, Y: height - 80, Width: width - 76, Height: 50 }));
  return shown.map((index) => placement(widgets[index]!, boxes.get(index)!, { Tile: slots[index]!.tile }));
}

const presetOf = (scene: Scene, layouts: LayoutInfo[]) => layouts.find((candidate) => candidate.id === scene.Layout) ?? layouts[0]!;

export function placementsOf(scene: Scene, layouts: LayoutInfo[], design: { width: number; height: number }): WidgetPlacement[] {
  if (scene.Layout === 'Custom') return scene.Placements;
  const sx = baseWidth / design.width;
  const sy = baseHeight / design.height;
  return arrange(presetOf(scene, layouts), scene.Widgets, design.width, design.height).map((item) => ({ ...item, X: item.X * sx, Y: item.Y * sy, Width: item.Width * sx, Height: item.Height * sy }));
}

export const scrimOf = (scene: Scene, layouts: LayoutInfo[]): Scene['Scrim'] => (scene.Layout === 'Custom' ? scene.Scrim : presetOf(scene, layouts).scrim);

export const customPatch = (scene: Scene, layouts: LayoutInfo[], Placements: WidgetPlacement[]): Partial<Scene> => ({ Layout: 'Custom', Placements, Widgets: [], Scrim: scrimOf(scene, layouts) });

export function withoutScene(settings: Settings, id: string): Partial<Settings> {
  const Scenes = settings.Scenes.filter((scene) => scene.Id !== id);
  const first = Scenes[0]!.Id;
  return {
    Scenes,
    SceneMusic: settings.SceneMusic === id ? first : settings.SceneMusic,
    SceneIdle: settings.SceneIdle === id ? first : settings.SceneIdle,
    SceneOverride: settings.SceneOverride === id ? '' : settings.SceneOverride,
  };
}

export const presetPatch = (layout: LayoutInfo): Partial<Scene> => ({ Layout: layout.id, Widgets: layout.slots.map((slot) => slot.default), Placements: [] });

const startingSizes: Record<string, [number, number]> = {
  lyrics: [1100, 464],
  cover: [420, 464],
  details: [440, 464],
  songline: [1844, 50],
  clock: [640, 400],
  pc: [1100, 300],
  network: [840, 300],
  weather: [520, 400],
  agents: [640, 380],
  fps: [1100, 300],
  drives: [1100, 300],
};

export function newPlacement(widget: string): WidgetPlacement {
  const [Width, Height] = startingSizes[widget] ?? [600, 300];
  return placement(widget, { X: (baseWidth - Width) / 2, Y: widget === 'songline' ? baseHeight - 80 : (baseHeight - Height) / 2, Width, Height });
}
