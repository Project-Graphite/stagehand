import type { IconName } from './components/ui/index.ts';
import type { AppInfo, LayoutInfo, Scene, SceneOptions, SlotConfig, SlotInfo } from './bridge.ts';

export const defaultSceneOptions: SceneOptions = {
  ClockHour24: true,
  ClockSeconds: false,
  ClockDate: true,
  ClockDateStyle: 'Full',
  ClockScale: 1,
  ClockWeight: 'Light',
  PcCpu: true,
  PcGpu: true,
  PcVram: true,
  PcRam: true,
  PcStyle: 'Auto',
  PcDetails: true,
  CoverScale: 1,
  CoverRadius: 18,
  CoverShadow: true,
  CoverTitle: true,
  CoverArtist: true,
  DetailsProgress: true,
  DetailsAlbum: true,
  DetailsTrack: true,
  WeatherCondition: true,
  WeatherRange: true,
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
  Slots: [],
  Scrim: 'Gradient',
  Visualizer: 'Off',
  VisualizerColor: '',
  VisualizerOpacity: 1,
  VisualizerHeight: 1,
  VisualizerPosition: 'Bottom',
  Dim: 1,
  Accent: '',
  TextColor: '',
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
  weather: 'cloud',
};

export interface Box {
  x: number;
  y: number;
  width: number;
  height: number;
}

export interface SceneLayout {
  configs: SlotConfig[];
  widgets: string[];
  scrim: Scene['Scrim'];
}

const baseWidth = 1920;
const baseHeight = 464;

export function designSize(screen: AppInfo['lyricsScreen']) {
  const width = screen?.width ?? baseWidth;
  const height = screen?.height ?? baseHeight;
  const scale = Math.min(width / baseWidth, height / baseHeight);
  return { width: Math.round(width / scale), height: Math.round(height / scale) };
}

export const slotConfigOf = (slot: SlotInfo): SlotConfig => ({ Weight: slot.weight || 1, Fixed: slot.fixed, Gap: slot.gap, Edge: slot.edge, MinWidth: slot.minWidth, Line: slot.line, Tile: slot.tile, AlignX: '', AlignY: '' });

export function layoutOf(scene: Scene, layouts: LayoutInfo[]): SceneLayout {
  if (scene.Layout === 'Custom') return { configs: scene.Slots, widgets: scene.Slots.map((_, index) => scene.Widgets[index] ?? ''), scrim: scene.Scrim };
  const layout = layouts.find((candidate) => candidate.id === scene.Layout) ?? layouts[0]!;
  return { configs: layout.slots.map(slotConfigOf), widgets: layout.slots.map((_, index) => scene.Widgets[index] ?? ''), scrim: layout.scrim };
}

export function compact({ configs, widgets, scrim }: SceneLayout): SceneLayout {
  const kept = widgets.map((widget, index) => (widget ? index : -1)).filter((index) => index >= 0);
  return { configs: kept.map((index) => configs[index]!), widgets: kept.map((index) => widgets[index]!), scrim };
}

export const customPatch = ({ configs, widgets, scrim }: SceneLayout): Partial<Scene> => ({ Layout: 'Custom', Slots: configs, Widgets: widgets, Scrim: scrim });

export function arrange({ configs, widgets }: SceneLayout, width: number, height: number): (Box | null)[] {
  const boxes: (Box | null)[] = configs.map(() => null);
  const all = configs.map((config, index) => (widgets[index] && width >= config.MinWidth ? index : -1)).filter((index) => index >= 0);
  const hasLine = all.some((index) => configs[index]!.Line);
  const rowTop = hasLine ? 30 : 0;
  const rowHeight = hasLine ? height - 110 : height;
  const art = Math.max(220, Math.min(560, height - 112));
  const size = (config: SlotConfig) => (config.Fixed < 0 ? art : config.Fixed);
  const row = all.filter((index) => !configs[index]!.Line);
  if (row.length > 0) {
    const specs = row.map((index) => configs[index]!);
    const weights = specs.filter((spec) => spec.Fixed === 0).reduce((sum, spec) => sum + spec.Weight, 0);
    const free = Math.max(0, width - specs[0]!.Edge - specs[specs.length - 1]!.Edge - specs.slice(1).reduce((sum, spec) => sum + spec.Gap, 0) - specs.reduce((sum, spec) => sum + size(spec), 0));
    let x = specs[0]!.Edge;
    row.forEach((index, position) => {
      const spec = specs[position]!;
      if (position > 0) x += spec.Gap;
      const slotWidth = spec.Fixed === 0 ? (free * spec.Weight) / weights : size(spec);
      boxes[index] = { x, y: rowTop, width: slotWidth, height: rowHeight };
      x += slotWidth;
    });
  }
  all.filter((index) => configs[index]!.Line).forEach((index) => {
    boxes[index] = { x: 38, y: height - 80, width: width - 76, height: 50 };
  });
  return boxes;
}

export function newSlot(widget: string, previous: SlotConfig | undefined): SlotConfig {
  return {
    Weight: 1,
    Fixed: widget === 'cover' ? -1 : widget === 'details' ? 384 : 0,
    Gap: 40,
    Edge: previous?.Edge ?? 72,
    MinWidth: 0,
    Line: widget === 'songline',
    Tile: false,
    AlignX: '',
    AlignY: '',
  };
}

export function addWidget(current: SceneLayout, widget: string): SceneLayout {
  const base = compact(current);
  const slot = newSlot(widget, base.configs[base.configs.length - 1]);
  return { ...base, configs: [...base.configs, slot], widgets: [...base.widgets, widget] };
}

export function removeWidget(current: SceneLayout, widget: string): SceneLayout {
  const base = compact(current);
  const keep = base.widgets.map((candidate) => candidate !== widget);
  return { ...base, configs: base.configs.filter((_, index) => keep[index]), widgets: base.widgets.filter((_, index) => keep[index]) };
}

export function moveWidget(current: SceneLayout, widget: string, to: number): SceneLayout {
  const base = compact(current);
  const rowIndexes = base.configs.map((config, index) => (config.Line ? -1 : index)).filter((index) => index >= 0);
  const from = rowIndexes.findIndex((index) => base.widgets[index] === widget);
  if (from < 0 || to < 0 || to >= rowIndexes.length || from === to) return base;
  const units = rowIndexes.map((index) => ({ widget: base.widgets[index]!, Weight: base.configs[index]!.Weight, Fixed: base.configs[index]!.Fixed, MinWidth: base.configs[index]!.MinWidth, Tile: base.configs[index]!.Tile }));
  units.splice(to, 0, ...units.splice(from, 1));
  const configs = [...base.configs];
  const widgets = [...base.widgets];
  rowIndexes.forEach((index, position) => {
    const { widget: moved, ...unit } = units[position]!;
    configs[index] = { ...configs[index]!, ...unit };
    widgets[index] = moved;
  });
  return { ...base, configs, widgets };
}

export function setSlot(current: SceneLayout, widget: string, patch: Partial<SlotConfig>): SceneLayout {
  const base = compact(current);
  return { ...base, configs: base.configs.map((config, index) => (base.widgets[index] === widget ? { ...config, ...patch } : config)) };
}

export function setEdge(current: SceneLayout, side: 'start' | 'end', edge: number): SceneLayout {
  const base = compact(current);
  const row = base.configs.map((config, index) => (config.Line ? -1 : index)).filter((index) => index >= 0);
  const target = side === 'start' ? row[0] : row[row.length - 1];
  return { ...base, configs: base.configs.map((config, index) => (index === target ? { ...config, Edge: Math.max(0, Math.min(400, Math.round(edge))) } : config)) };
}

export function resizeBetween(current: SceneLayout, left: string, right: string, delta: number, boxes: (Box | null)[]): SceneLayout {
  const base = compact(current);
  const leftIndex = base.widgets.indexOf(left);
  const rightIndex = base.widgets.indexOf(right);
  const leftBox = boxes[leftIndex];
  const rightBox = boxes[rightIndex];
  if (!leftBox || !rightBox) return base;
  const leftConfig = base.configs[leftIndex]!;
  const rightConfig = base.configs[rightIndex]!;
  const minimum = 80;
  const apply = (changes: [number, Partial<SlotConfig>][]) => ({ ...base, configs: base.configs.map((config, index) => ({ ...config, ...(changes.find(([target]) => target === index)?.[1] ?? {}) })) });
  if (leftConfig.Fixed === 0 && rightConfig.Fixed === 0) {
    const total = leftBox.width + rightBox.width;
    const nextLeft = Math.max(minimum, Math.min(total - minimum, leftBox.width + delta));
    const sum = leftConfig.Weight + rightConfig.Weight;
    const round = (value: number) => Math.round(value * 100) / 100;
    return apply([[leftIndex, { Weight: round((sum * nextLeft) / total) }], [rightIndex, { Weight: round((sum * (total - nextLeft)) / total) }]]);
  }
  if (rightConfig.Fixed !== 0 && leftConfig.Fixed === 0) return apply([[rightIndex, { Fixed: Math.max(minimum, Math.round(rightBox.width - delta)) }]]);
  return apply([[leftIndex, { Fixed: Math.max(minimum, Math.round(leftBox.width + delta)) }]]);
}
