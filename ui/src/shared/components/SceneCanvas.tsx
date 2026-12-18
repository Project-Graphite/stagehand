import { useEffect, useRef, useState, type CSSProperties, type KeyboardEvent, type PointerEvent, type ReactNode } from 'react';
import type { Scene, WidgetAlign, WidgetPlacement } from '../bridge/bridge.ts';
import { baseHeight, baseWidth, designSize, placementsOf, scrimOf, widgetIcons } from '../utils/scenes.ts';
import { useStore } from '../store/store.tsx';
import { followsLighting, lighten } from '../utils/lighting.ts';
import { BackdropPreview, scrimBackground } from './BackdropPreview.tsx';
import { useActiveLighting } from './LightingLink.tsx';
import { Icon } from './ui/index.ts';
import './scene.css';

const dragThreshold = 4;
const grid = 16;
const minimum = 40;
const muted = '#9a9ca6';

function useStage(scene: Scene) {
  const { settings, app } = useStore();
  const design = designSize(app.lyricsScreen);
  const link = useActiveLighting();
  const linked = (value: string, amount: number, fallback: string) => (value === followsLighting ? (link.colour ? lighten(link.colour, amount) : fallback) : value || fallback);
  return {
    colours: { ink: linked(scene.TextColor, 0.7, '#ececef'), accent: linked(scene.Accent, 0.45, '#f7c23b') },
    look: scene.UseSharedBackground ? settings.Backdrop : scene,
    design,
    placements: placementsOf(scene, app.layouts, design),
    scrim: scrimOf(scene, app.layouts),
    labels: Object.fromEntries(app.widgets.map((widget) => [widget.id, widget.label])) as Record<string, string>,
  };
}

const u = (value: number) => `${(value / baseWidth) * 100}cqw`;

const share = (align: WidgetAlign, natural: number) => (align === 'Start' ? 0 : align === 'End' ? 1 : align === 'Center' ? 0.5 : natural);

function Fitted({ item, natural, padding, max, stretch = false, fitWidth = true, bottom = false, children }: { item: WidgetPlacement; natural: { width: number; height: number }; padding: number; max: number; stretch?: boolean; fitWidth?: boolean; bottom?: boolean; children: ReactNode }) {
  const room = (size: number) => Math.max(1, size - 2 * padding);
  const scale = Math.min(max * item.Scale, room(item.Height) / natural.height, fitWidth ? room(item.Width) / natural.width : Infinity);
  const fill = stretch && !item.AlignX;
  const width = fill ? item.Width / scale : Math.min(natural.width, item.Width / scale);
  const left = (item.Width - width * scale) * (fill ? 0 : share(item.AlignX, 0.5));
  const top = (item.Height - natural.height * scale) * share(item.AlignY, bottom ? 1 : 0.5);
  return (
    <div className="absolute" style={{ left: u(left), top: u(top), width: u(width), height: u(natural.height), transform: `scale(${scale})`, transformOrigin: '0 0' }}>
      {children}
    </div>
  );
}

const bar = (width: string, height: number, background: string, opacity = 1) => <span className="block rounded-full" style={{ width, height: u(height), background, opacity }} />;

const trendLine = 'M0 14 L12 11 L25 13 L37 8 L50 10 L62 5 L75 9 L87 6 L100 8';

const sparkline = (height: number, colour: string) => (
  <svg className="block" preserveAspectRatio="none" style={{ width: '100%', height: u(height) }} viewBox="0 0 100 20">
    <path d={`${trendLine} V20 H0Z`} fill={colour} opacity={0.18} />
    <path d={trendLine} fill="none" opacity={0.8} stroke={colour} strokeWidth={1.5} vectorEffect="non-scaling-stroke" />
  </svg>
);

function MeterGroup({ item, metrics, tiles, compact, details, history, ink }: { item: WidgetPlacement; metrics: number; tiles: boolean; compact: boolean; details: boolean; history: boolean; ink: string }) {
  const graph = history && !compact;
  const rows = Array.from({ length: metrics }, (_, index) => (
    <div className={tiles ? 'stage-card grid min-w-0 flex-1 content-center' : 'grid'} key={index} style={{ gap: u(tiles ? 16 : 10), ...(tiles ? { padding: u(28), margin: u(10) } : {}) }}>
      {bar('35%', tiles ? 16 : 14, muted)}
      {bar(`${40 + ((index * 23) % 50)}%`, tiles ? 64 : 30, ink)}
      {!compact && (graph ? sparkline(tiles ? 48 : 28, ink) : bar('100%', tiles ? 10 : 8, ink, 0.35))}
    </div>
  ));
  const tileGrowth = graph ? 38 : 0;
  const rowGrowth = graph ? 20 : 0;
  return tiles ? (
    <Fitted item={item} max={1} natural={{ width: Math.max(1, metrics) * 369, height: (details ? 323 : 265) + tileGrowth }} padding={0} stretch>
      <div className="flex size-full items-center">{rows}</div>
    </Fitted>
  ) : (
    <Fitted item={item} max={1} natural={{ width: 384, height: 34 + metrics * (compact ? 79 : (details ? 111 : 87) + rowGrowth) }} padding={16}>
      <div className="stage-card grid size-full content-start" style={{ padding: `${u(24)} ${u(28)}`, gap: u(18) }}>
        {rows}
      </div>
    </Fitted>
  );
}

function Glyph({ item, scene, colours: { ink, accent } }: { item: WidgetPlacement; scene: Scene; colours: { ink: string; accent: string } }) {
  const options = scene.Options;
  const widget = item.Widget;

  if (widget === 'lyrics') {
    const rows = [
      [0.55, 0.3],
      [0.8, 0.5],
      [1, 1],
      [0.7, 0.5],
      [0.45, 0.3],
    ] as const;
    return (
      <div className="absolute inset-0 grid content-center" style={{ gap: u(18 * item.Scale), padding: u(24) }}>
        {rows.map(([width, opacity], index) => (
          <span className="block rounded-full" key={index} style={{ width: `${width * 100}%`, height: u((index === 2 ? 30 : 22) * item.Scale), background: index === 2 ? ink : muted, opacity }} />
        ))}
      </div>
    );
  }
  if (widget === 'cover') {
    const art = Math.max(0, Math.min(item.Width, item.Height - 80, Math.min(item.Width, Math.max(220, Math.min(560, item.Height - 112))) * item.Scale));
    const left = (item.Width - art) * share(item.AlignX, 0.5);
    const top = (item.Height - art - 80) * share(item.AlignY, 0.5);
    return (
      <div className="absolute inset-0">
        <div className="absolute" style={{ left: u(left), top: u(top), width: u(art), height: u(art), borderRadius: u(options.CoverRadius), background: 'linear-gradient(135deg, #1b6fe0, #e03a7c)', boxShadow: options.CoverShadow ? '0 4px 10px rgb(0 0 0 / .5)' : undefined }} />
        {options.CoverTitle && <span className="absolute block rounded-full" style={{ left: u(left), top: u(top + art + 20), width: u(art * 0.6), height: u(20), background: ink, opacity: 0.9 }} />}
        {options.CoverArtist && <span className="absolute block rounded-full" style={{ left: u(left), top: u(top + art + (options.CoverTitle ? 56 : 20)), width: u(art * 0.4), height: u(16), background: muted }} />}
      </div>
    );
  }
  if (widget === 'details') {
    const height = 77 + (options.DetailsProgress ? 172 : 0) + (options.DetailsAlbum ? 52 : 0) + (options.DetailsTrack ? 41 : 0);
    return (
      <Fitted item={item} max={1} natural={{ width: 384, height }} padding={16}>
        <div className="stage-card grid size-full content-start" style={{ padding: `${u(24)} ${u(28)}`, gap: u(14) }}>
          {bar('35%', 16, muted)}
          {options.DetailsProgress && (
            <>
              <span className="font-mono leading-none" style={{ fontSize: u(96), color: ink }}>1:23</span>
              {bar('100%', 12, ink, 0.7)}
            </>
          )}
          {options.DetailsAlbum && bar('75%', 22, ink, 0.9)}
          {options.DetailsTrack && bar('45%', 18, muted)}
        </div>
      </Fitted>
    );
  }
  const card = scene.GlassCards;
  const cardStyle = { color: ink, padding: card ? `${u(24)} ${u(48)} ${u(30)}` : undefined };
  const cardClass = `grid size-full content-start justify-items-center whitespace-nowrap ${card ? 'stage-card' : ''}`;
  const carded = (natural: { width: number; height: number }) => (card ? { width: natural.width + 96, height: natural.height + 54 } : natural);

  if (widget === 'clock') {
    const text = options.ClockHour24 ? (options.ClockSeconds ? '21:45:30' : '21:45') : options.ClockSeconds ? '9:45:30 PM' : '9:45 PM';
    const weight = options.ClockWeight === 'Bold' ? 700 : options.ClockWeight === 'Regular' ? 400 : 300;
    if (item.Tile) {
      return (
        <Fitted item={item} max={1} natural={{ width: Math.max(369, 76 + text.length * 58), height: 323 }} padding={0} stretch>
          <div className="stage-card grid size-full content-center" style={{ padding: u(28), gap: u(12), color: ink }}>
            {bar('30%', 16, muted)}
            <span className="font-mono leading-none font-bold" style={{ fontSize: u(96) }}>{text}</span>
            {options.ClockDate && bar('45%', 18, muted)}
          </div>
        </Fitted>
      );
    }
    const factor = weight === 700 ? 0.52 : weight === 400 ? 0.5 : 0.48;
    return (
      <Fitted item={item} max={2} natural={carded({ width: Math.max(140, text.length * 150 * factor), height: options.ClockDate ? 282 : 200 })} padding={32}>
        <div className={cardClass} style={cardStyle}>
          <span className="font-sans" style={{ fontSize: u(150), lineHeight: u(200), fontWeight: weight }}>
            {text}
          </span>
          {options.ClockDate && (
            <>
              <span style={{ fontSize: u(34), lineHeight: u(47), fontWeight: 600 }}>Saturday</span>
              <span style={{ fontSize: u(26), lineHeight: u(35), color: muted }}>{options.ClockDateStyle === 'Numeric' ? '28' : options.ClockDateStyle === 'Short' ? '28 Nov' : '28 November'}</span>
            </>
          )}
        </div>
      </Fitted>
    );
  }
  if (widget === 'pc') {
    const metrics = [options.PcCpu, options.PcGpu, options.PcVram, options.PcRam].filter(Boolean).length;
    const tiles = options.PcStyle === 'Tiles' || (options.PcStyle === 'Auto' && item.Width / item.Height >= 1.8);
    return <MeterGroup compact={options.PcStyle === 'Compact'} details={options.PcDetails} history={options.PcHistory} ink={ink} item={item} metrics={metrics} tiles={tiles} />;
  }
  if (widget === 'network') {
    const metrics = [options.NetworkDown, options.NetworkUp, options.NetworkPing].filter(Boolean).length;
    return <MeterGroup compact={false} details history={options.NetworkHistory} ink={ink} item={item} metrics={metrics} tiles={item.Width / item.Height >= 1.8} />;
  }
  if (widget === 'fps') {
    const metrics = 1 + (options.FpsLows ? 2 : 0) + (options.FpsFrameTime ? 1 : 0);
    return <MeterGroup compact={false} details history={options.FpsHistory} ink={ink} item={item} metrics={metrics} tiles={item.Width / item.Height >= 1.8} />;
  }
  if (widget === 'drives') {
    const metrics = 2 + (options.DrivesSpeed ? 2 : 0);
    return <MeterGroup compact={false} details history={false} ink={ink} item={item} metrics={metrics} tiles={item.Width / item.Height >= 1.8} />;
  }
  if (widget === 'weather') {
    return (
      <Fitted item={item} max={1.6} natural={carded({ width: options.WeatherHourly ? 480 : 340, height: 25 + 160 + (options.WeatherCondition ? 46 : 0) + (options.WeatherRange ? 35 : 0) + (options.WeatherHourly ? 89 : 0) })} padding={32}>
        <div className={cardClass} style={cardStyle}>
          <span style={{ fontSize: u(18), lineHeight: u(25), color: muted, fontWeight: 600 }}>WEATHER</span>
          <span style={{ fontSize: u(120), lineHeight: u(160), fontWeight: 300 }}>18°</span>
          {options.WeatherCondition && <span style={{ fontSize: u(34), lineHeight: u(46), fontWeight: 600 }}>Partly cloudy</span>}
          {options.WeatherRange && <span style={{ fontSize: u(26), lineHeight: u(35), color: muted }}>H 21°   L 12°</span>}
          {options.WeatherHourly && (
            <span className="flex" style={{ marginTop: u(18) }}>
              {[19, 20, 18, 17].map((degrees, index) => (
                <span className="grid justify-items-center" key={index} style={{ padding: `0 ${u(16)}` }}>
                  <span style={{ fontSize: u(22), lineHeight: u(30), color: muted }}>{options.ClockHour24 ? `${15 + index}:00` : `${3 + index} PM`}</span>
                  <span style={{ fontSize: u(30), lineHeight: u(41), fontWeight: 600 }}>{degrees}°</span>
                </span>
              ))}
            </span>
          )}
        </div>
      </Fitted>
    );
  }
  if (widget === 'agents') {
    const rows = [
      { on: options.AgentsClaude, waiting: true, width: '70%' },
      { on: options.AgentsCodex, waiting: false, width: '55%' },
      { on: options.AgentsClaude, waiting: false, width: '62%' },
    ].filter((row) => row.on);
    return (
      <Fitted item={item} max={1.5} natural={{ width: 560, height: 83 + Math.max(1, rows.length) * 87 }} padding={16}>
        <div className="stage-card grid size-full content-start" style={{ padding: `${u(24)} ${u(28)} ${u(26)}` }}>
          {bar('45%', 24, muted)}
          {rows.length === 0 && <span style={{ marginTop: u(30) }}>{bar('80%', 22, muted)}</span>}
          {rows.map((row, index) => (
            <div className="flex items-start" key={index} style={{ gap: u(16), marginTop: u(26) }}>
              <span className="block shrink-0 rounded-full" style={{ width: u(14), height: u(14), marginTop: u(10), background: row.waiting ? '#5bd68a' : '#d7a54a' }} />
              <span className="grid flex-1" style={{ gap: u(12) }}>
                {bar(row.width, 26, ink)}
                {bar('50%', 18, muted)}
              </span>
            </div>
          ))}
        </div>
      </Fitted>
    );
  }
  return (
    <Fitted bottom fitWidth={false} item={item} max={1} natural={{ width: 900, height: 44 }} padding={0} stretch>
      <div className="flex size-full items-end overflow-hidden" style={{ gap: u(18), padding: `0 ${u(10)}` }}>
        {bar('22%', 26, ink)}
        {bar('30%', 26, accent, 0.6)}
      </div>
    </Fitted>
  );
}

function Stage({ scene, scrim, children, className = '', grid: showGrid = false }: { scene: Scene; scrim: Scene['Scrim']; children?: ReactNode; className?: string; grid?: boolean }) {
  const { look, design } = useStage(scene);
  return (
    <div className={`relative overflow-hidden border border-line bg-paper ${className}`} data-style={scene.Style} style={{ aspectRatio: `${design.width} / ${design.height}`, containerType: 'inline-size', borderRadius: 'var(--radius-panel)' }}>
      <BackdropPreview designWidth={design.width} look={look} />
      <div className="absolute inset-0" style={{ background: scrimBackground(scrim, scene.Dim) }} />
      {scene.Style !== 'Default' && <div className="stage-style" data-style={scene.Style} />}
      {showGrid && <div className="stage-grid" style={{ backgroundSize: `${u(grid)} ${u(grid)}` }} />}
      {children}
    </div>
  );
}

const positionOf = (item: WidgetPlacement): CSSProperties => ({ left: `${(item.X / baseWidth) * 100}%`, top: `${(item.Y / baseHeight) * 100}%`, width: `${(item.Width / baseWidth) * 100}%`, height: `${(item.Height / baseHeight) * 100}%` });

export function SceneThumb({ scene, className = '' }: { scene: Scene; className?: string }) {
  const { placements, scrim, colours } = useStage(scene);
  return (
    <Stage className={className} scene={scene} scrim={scrim}>
      {placements.map((item) => (
        <div className="absolute overflow-hidden" key={item.Widget} style={positionOf(item)}>
          <Glyph colours={colours} item={item} scene={scene} />
        </div>
      ))}
    </Stage>
  );
}

type Handle = 'nw' | 'n' | 'ne' | 'e' | 'se' | 's' | 'sw' | 'w';
const handles: Handle[] = ['nw', 'n', 'ne', 'e', 'se', 's', 'sw', 'w'];

interface Drag {
  widget: string;
  handle: Handle | null;
  x: number;
  y: number;
  base: WidgetPlacement;
  active: boolean;
}

interface Draft {
  item: WidgetPlacement;
  guides: { x: number[]; y: number[] };
  resizing?: boolean;
}

const clamp = (value: number, low: number, high: number) => Math.min(Math.max(value, low), high);

function targetsOf(others: WidgetPlacement[], axis: 'x' | 'y') {
  const size = axis === 'x' ? baseWidth : baseHeight;
  return [0, size / 2, size, ...others.flatMap((other) => (axis === 'x' ? [other.X, other.X + other.Width / 2, other.X + other.Width] : [other.Y, other.Y + other.Height / 2, other.Y + other.Height]))];
}

function nearest(points: number[], targets: number[], tolerance: number) {
  let best: { offset: number; guide: number } | null = null;
  for (const point of points) for (const target of targets) if (Math.abs(target - point) <= tolerance && (!best || Math.abs(target - point) < Math.abs(best.offset))) best = { offset: target - point, guide: target };
  return best;
}

function moveBox(base: WidgetPlacement, dx: number, dy: number, others: WidgetPlacement[], tolerance: number | null): Draft {
  let X = clamp(base.X + dx, 0, baseWidth - base.Width);
  let Y = clamp(base.Y + dy, 0, baseHeight - base.Height);
  const guides = { x: [] as number[], y: [] as number[] };
  if (tolerance === null) return { item: { ...base, X: Math.round(X), Y: Math.round(Y) }, guides };
  const snapX = nearest([X, X + base.Width / 2, X + base.Width], targetsOf(others, 'x'), tolerance);
  const snapY = nearest([Y, Y + base.Height / 2, Y + base.Height], targetsOf(others, 'y'), tolerance);
  X = snapX ? X + snapX.offset : Math.round(X / grid) * grid;
  Y = snapY ? Y + snapY.offset : Math.round(Y / grid) * grid;
  if (snapX) guides.x.push(snapX.guide);
  if (snapY) guides.y.push(snapY.guide);
  return { item: { ...base, X: clamp(X, 0, baseWidth - base.Width), Y: clamp(Y, 0, baseHeight - base.Height) }, guides };
}

function resizeBox(base: WidgetPlacement, handle: Handle, dx: number, dy: number, others: WidgetPlacement[], tolerance: number | null): Draft {
  const guides = { x: [] as number[], y: [] as number[] };
  const fix = (value: number, axis: 'x' | 'y') => {
    if (tolerance === null) return Math.round(value);
    const snap = nearest([value], targetsOf(others, axis), tolerance);
    if (snap) guides[axis].push(snap.guide);
    return snap ? snap.guide : Math.round(value / grid) * grid;
  };
  let left = base.X;
  let right = base.X + base.Width;
  let top = base.Y;
  let bottom = base.Y + base.Height;
  if (handle.includes('w')) left = clamp(fix(left + dx, 'x'), 0, right - minimum);
  if (handle.includes('e')) right = clamp(fix(right + dx, 'x'), left + minimum, baseWidth);
  if (handle.includes('n')) top = clamp(fix(top + dy, 'y'), 0, bottom - minimum);
  if (handle.includes('s')) bottom = clamp(fix(bottom + dy, 'y'), top + minimum, baseHeight);
  return { item: { ...base, X: left, Y: top, Width: right - left, Height: bottom - top }, guides };
}

const arrows: Record<string, [number, number]> = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] };

export function SceneCanvas({ scene, selected, snap, showGrid, onSelect, onChange, onRemove }: { scene: Scene; selected: string; snap: boolean; showGrid: boolean; onSelect: (widget: string) => void; onChange: (placements: WidgetPlacement[]) => void; onRemove: (widget: string) => void }) {
  const { placements, scrim, labels, colours } = useStage(scene);
  const root = useRef<HTMLDivElement>(null);
  const drag = useRef<Drag | null>(null);
  const pointer = useRef({ x: 0, y: 0, free: false });
  const frame = useRef(0);
  const latest = useRef<Draft | null>(null);
  const [draft, setDraft] = useState<Draft | null>(null);
  const [width, setWidth] = useState(0);

  const show = (next: Draft | null) => {
    latest.current = next;
    setDraft(next);
  };

  useEffect(() => {
    const observer = new ResizeObserver(([entry]) => setWidth(entry!.contentRect.width));
    observer.observe(root.current!);
    const escape = (event: globalThis.KeyboardEvent) => {
      if (event.key !== 'Escape' || !drag.current) return;
      event.stopPropagation();
      drag.current = null;
      cancelAnimationFrame(frame.current);
      show(null);
    };
    window.addEventListener('keydown', escape, true);
    return () => {
      observer.disconnect();
      window.removeEventListener('keydown', escape, true);
    };
  }, []);

  const commit = () => {
    const item = latest.current?.item;
    show(null);
    if (item) onChange(placements.map((candidate) => (candidate.Widget === item.Widget ? item : candidate)));
  };
  const compute = () => {
    frame.current = 0;
    const current = drag.current;
    if (!current?.active) return;
    const rect = root.current!.getBoundingClientRect();
    const dx = ((pointer.current.x - current.x) / rect.width) * baseWidth;
    const dy = ((pointer.current.y - current.y) / rect.height) * baseHeight;
    const tolerance = !snap || pointer.current.free ? null : (6 / rect.width) * baseWidth;
    const others = placements.filter((candidate) => candidate.Widget !== current.widget);
    show(current.handle ? { ...resizeBox(current.base, current.handle, dx, dy, others, tolerance), resizing: true } : moveBox(current.base, dx, dy, others, tolerance));
  };
  const begin = (event: PointerEvent, widget: string, handle: Handle | null) => {
    if (event.button !== 0) return;
    const base = placements.find((candidate) => candidate.Widget === widget)!;
    event.currentTarget.setPointerCapture(event.pointerId);
    drag.current = { widget, handle, x: event.clientX, y: event.clientY, base, active: handle !== null };
    pointer.current = { x: event.clientX, y: event.clientY, free: event.altKey };
  };
  const move = (event: PointerEvent) => {
    const current = drag.current;
    if (!current) return;
    pointer.current = { x: event.clientX, y: event.clientY, free: event.altKey };
    if (!current.active && Math.hypot(event.clientX - current.x, event.clientY - current.y) < dragThreshold) return;
    current.active = true;
    if (!frame.current) frame.current = requestAnimationFrame(compute);
  };
  const end = (event: PointerEvent) => {
    if (!drag.current) return;
    event.currentTarget.releasePointerCapture(event.pointerId);
    cancelAnimationFrame(frame.current);
    compute();
    drag.current = null;
    commit();
  };
  const keys = (event: KeyboardEvent, item: WidgetPlacement) => {
    if (event.key === 'Delete' || event.key === 'Backspace') {
      event.preventDefault();
      return onRemove(item.Widget);
    }
    const step = arrows[event.key];
    if (!step) return;
    event.preventDefault();
    const size = event.shiftKey ? 10 : 1;
    show(moveBox(latest.current?.item.Widget === item.Widget ? latest.current.item : item, step[0] * size, step[1] * size, [], null));
  };

  const shown = placements.map((item) => (draft?.item.Widget === item.Widget ? draft.item : item));
  const active = shown.find((item) => item.Widget === selected);
  const rendered = (size: number) => (size / baseWidth) * width;
  const crowded = (handle: Handle) => (handle === 'e' || handle === 'w' ? rendered(active!.Height) < 36 : handle === 'n' || handle === 's' ? rendered(active!.Width) < 36 : false);

  return (
    <div className="stage-canvas relative select-none" onPointerDown={() => onSelect('')} ref={root}>
      <Stage grid={showGrid || draft !== null} scene={scene} scrim={scrim}>
        {shown.map((item, index) => (
          <div
            aria-label={`${labels[item.Widget] ?? item.Widget}, ${Math.round(item.X)}, ${Math.round(item.Y)}, ${Math.round(item.Width)} by ${Math.round(item.Height)}`}
            aria-pressed={item.Widget === selected}
            className="stage-module"
            key={item.Widget}
            onFocus={() => onSelect(item.Widget)}
            onKeyDown={(event) => keys(event, item)}
            onKeyUp={(event) => arrows[event.key] && commit()}
            onPointerCancel={end}
            onPointerDown={(event) => {
              event.stopPropagation();
              onSelect(item.Widget);
              begin(event, item.Widget, null);
            }}
            onPointerMove={move}
            onPointerUp={end}
            role="button"
            style={{ ...positionOf(item), zIndex: index + 1 }}
            tabIndex={0}
          >
            <Glyph colours={colours} item={item} scene={scene} />
            <span className="stage-chip">
              <Icon name={widgetIcons[item.Widget] ?? 'square'} size={11} />
              {labels[item.Widget] ?? item.Widget}
            </span>
          </div>
        ))}
        {active && (
          <div className="stage-frame" style={{ ...positionOf(active), zIndex: shown.length + 2 }}>
            {handles
              .filter((handle) => !crowded(handle))
              .map((handle) => (
                <div
                  aria-hidden="true"
                  className="stage-grip"
                  data-handle={handle}
                  key={handle}
                  onPointerCancel={end}
                  onPointerDown={(event) => {
                    event.stopPropagation();
                    begin(event, active.Widget, handle);
                  }}
                  onPointerMove={move}
                  onPointerUp={end}
                />
              ))}
            {draft && <span className="stage-hud" data-below={active.Y < 40}>{draft.resizing ? `${Math.round(active.Width)} × ${Math.round(active.Height)}` : `${Math.round(active.X)}, ${Math.round(active.Y)}`}</span>}
          </div>
        )}
        {draft?.guides.x.map((x) => <div className="stage-guide" data-axis="x" data-centre={x === baseWidth / 2} key={`x${x}`} style={{ left: `${(x / baseWidth) * 100}%`, zIndex: shown.length + 3 }} />)}
        {draft?.guides.y.map((y) => <div className="stage-guide" data-axis="y" data-centre={y === baseHeight / 2} key={`y${y}`} style={{ top: `${(y / baseHeight) * 100}%`, zIndex: shown.length + 3 }} />)}
      </Stage>
    </div>
  );
}
