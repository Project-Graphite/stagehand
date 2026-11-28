import { useRef, useState, type CSSProperties, type KeyboardEvent, type PointerEvent, type ReactNode } from 'react';
import type { Scene } from '../bridge.ts';
import { arrange, compact, designSize, layoutOf, moveWidget, resizeBetween, setEdge, widgetIcons, type Box, type SceneLayout } from '../scenes.ts';
import { useStore } from '../store.tsx';
import { BackdropPreview, scrimBackground } from './BackdropPreview.tsx';
import { Icon } from './ui/index.ts';
import '../scene.css';

const dragThreshold = 5;

function useStage(scene: Scene) {
  const { settings, app } = useStore();
  const design = designSize(app.lyricsScreen);
  return { look: scene.UseSharedBackground ? settings.Backdrop : scene, design, layouts: app.layouts, labels: Object.fromEntries(app.widgets.map((widget) => [widget.id, widget.label])) as Record<string, string> };
}

const cqw = (value: number, design: number) => `${(value / design) * 100}cqw`;

function Glyph({ widget, box, scene, design }: { widget: string; box: Box; scene: Scene; design: number }) {
  const ink = scene.TextColor || '#ececef';
  const accent = scene.Accent || '#f7c23b';
  const u = (value: number) => cqw(value, design);
  if (widget === 'lyrics') {
    const rows = [
      [0.55, 0.3],
      [0.8, 0.5],
      [1, 1],
      [0.7, 0.5],
      [0.45, 0.3],
    ] as const;
    return (
      <div className="absolute inset-0 grid content-center" style={{ gap: u(18), padding: u(24) }}>
        {rows.map(([width, opacity], index) => (
          <span className="block rounded-full" key={index} style={{ width: `${width * 100}%`, height: u(index === 2 ? 22 : 16), background: index === 2 ? ink : '#9a9ca6', opacity }} />
        ))}
      </div>
    );
  }
  if (widget === 'cover') {
    const size = Math.min(box.width, box.height - 80);
    return (
      <div className="absolute inset-0">
        <div className="absolute" style={{ left: '50%', top: u(Math.max(0, (box.height - size - 70) / 2)), width: u(size * scene.Options.CoverScale), aspectRatio: '1', transform: 'translateX(-50%)', borderRadius: u(scene.Options.CoverRadius), background: `linear-gradient(135deg, #1b6fe0, #e03a7c)`, boxShadow: scene.Options.CoverShadow ? '0 4px 10px rgb(0 0 0 / .5)' : undefined }} />
        {scene.Options.CoverTitle && <span className="absolute block rounded-full" style={{ left: '14%', bottom: u(30), width: '52%', height: u(16), background: ink, opacity: 0.9 }} />}
        {scene.Options.CoverArtist && <span className="absolute block rounded-full" style={{ left: '14%', bottom: u(6), width: '34%', height: u(12), background: '#9a9ca6' }} />}
      </div>
    );
  }
  if (widget === 'details') {
    return (
      <div className="stage-card absolute grid content-center" style={{ inset: `${u(40)} ${u(12)}`, borderRadius: u(18), padding: u(20), gap: u(18) }}>
        <span className="block rounded-full" style={{ width: '45%', height: u(14), background: '#9a9ca6' }} />
        {scene.Options.DetailsProgress && <span className="block rounded-full" style={{ width: '100%', height: u(8), background: ink, opacity: 0.6 }} />}
        {scene.Options.DetailsAlbum && <span className="block rounded-full" style={{ width: '70%', height: u(12), background: '#9a9ca6' }} />}
        {scene.Options.DetailsTrack && <span className="block rounded-full" style={{ width: '55%', height: u(12), background: '#9a9ca6' }} />}
      </div>
    );
  }
  if (widget === 'clock') {
    const text = Math.min(box.height * 0.42, box.width * 0.2) * scene.Options.ClockScale;
    return (
      <div className="absolute inset-0 grid place-content-center text-center" style={{ color: ink }}>
        <span className="font-sans leading-none" style={{ fontSize: u(text), fontWeight: scene.Options.ClockWeight === 'Bold' ? 700 : scene.Options.ClockWeight === 'Regular' ? 400 : 300 }}>
          {scene.Options.ClockHour24 ? '21:45' : '9:45'}
          {scene.Options.ClockSeconds ? <span style={{ fontSize: u(text * 0.45) }}>:30</span> : null}
        </span>
        {scene.Options.ClockDate && <span style={{ fontSize: u(Math.max(18, text * 0.2)), opacity: 0.7 }}>Saturday</span>}
      </div>
    );
  }
  if (widget === 'pc') {
    const metrics = [scene.Options.PcCpu, scene.Options.PcGpu, scene.Options.PcVram, scene.Options.PcRam].filter(Boolean).length;
    const tiles = scene.Options.PcStyle === 'Tiles' || (scene.Options.PcStyle === 'Auto' && box.width / box.height >= 1.8);
    return (
      <div className={`absolute ${tiles ? 'flex items-center' : 'grid content-center'}`} style={{ inset: u(24), gap: u(16) }}>
        {Array.from({ length: metrics }, (_, index) => (
          <div className={tiles ? 'flex-1' : ''} key={index} style={{ display: 'grid', gap: u(8), ...(tiles ? { border: '1px solid rgb(255 255 255 / .15)', borderRadius: u(14), padding: u(14), background: 'rgb(255 255 255 / .06)' } : {}) }}>
            <span className="block rounded-full" style={{ width: '40%', height: u(10), background: '#9a9ca6' }} />
            <span className="block rounded-full" style={{ width: `${40 + ((index * 23) % 50)}%`, height: u(10), background: ink }} />
          </div>
        ))}
      </div>
    );
  }
  if (widget === 'weather') {
    return (
      <div className="absolute inset-0 grid place-content-center text-center" style={{ color: ink }}>
        <span className="leading-none font-light" style={{ fontSize: u(Math.min(box.height * 0.4, box.width * 0.25)) }}>
          18°
        </span>
        {scene.Options.WeatherCondition && <span style={{ fontSize: u(26), opacity: 0.8 }}>Partly cloudy</span>}
      </div>
    );
  }
  return (
    <div className="absolute inset-0 flex items-center" style={{ gap: u(14), paddingInline: u(10) }}>
      <span className="block rounded-full" style={{ width: '22%', height: u(14), background: ink }} />
      <span className="block rounded-full" style={{ width: '30%', height: u(14), background: accent, opacity: 0.6 }} />
    </div>
  );
}

function Stage({ scene, layout, children, className = '', showScrim = true }: { scene: Scene; layout: SceneLayout; children?: ReactNode; className?: string; showScrim?: boolean }) {
  const { look, design } = useStage(scene);
  return (
    <div className={`relative overflow-hidden border border-line bg-paper ${className}`} style={{ aspectRatio: `${design.width} / ${design.height}`, containerType: 'inline-size', borderRadius: 'var(--radius-panel)' }}>
      <BackdropPreview designWidth={design.width} look={look} />
      {showScrim && <div className="absolute inset-0" style={{ background: scrimBackground(layout.scrim, scene.Dim) }} />}
      {children}
    </div>
  );
}

function positionOf(box: Box, design: { width: number; height: number }): CSSProperties {
  return { left: `${(box.x / design.width) * 100}%`, top: `${(box.y / design.height) * 100}%`, width: `${(box.width / design.width) * 100}%`, height: `${(box.height / design.height) * 100}%` };
}

export function SceneThumb({ scene, layout, className = '' }: { scene: Scene; layout?: SceneLayout; className?: string }) {
  const { design, layouts } = useStage(scene);
  const shown = compact(layout ?? layoutOf(scene, layouts));
  const boxes = arrange(shown, design.width, design.height);
  return (
    <Stage className={className} layout={shown} scene={scene}>
      {boxes.map((box, index) => box && <div className="absolute" key={shown.widgets[index]} style={positionOf(box, design)}><Glyph box={box} design={design.width} scene={scene} widget={shown.widgets[index]!} /></div>)}
    </Stage>
  );
}

type Gesture =
  | { kind: 'resize'; left: string; right: string; startX: number; base: SceneLayout; boxes: (Box | null)[] }
  | { kind: 'edge'; side: 'start' | 'end'; startX: number; base: SceneLayout; edge: number }
  | { kind: 'move'; widget: string; startX: number; startY: number; active: boolean };

export function SceneCanvas({ scene, selected, onSelect, onLayout }: { scene: Scene; selected: string; onSelect: (widget: string) => void; onLayout: (layout: SceneLayout) => void }) {
  const { design, layouts, labels } = useStage(scene);
  const root = useRef<HTMLDivElement>(null);
  const gesture = useRef<Gesture | null>(null);
  const [draft, setDraft] = useState<SceneLayout | null>(null);
  const [moving, setMoving] = useState<{ widget: string; target: string; dx: number } | null>(null);
  const layout = draft ?? compact(layoutOf(scene, layouts));
  const boxes = arrange(layout, design.width, design.height);
  const row = layout.widgets.map((widget, index) => ({ widget, index, config: layout.configs[index]!, box: boxes[index] })).filter((item) => !item.config.Line && item.box);

  const designX = (clientX: number) => {
    const rect = root.current!.getBoundingClientRect();
    return ((clientX - rect.left) / rect.width) * design.width;
  };
  const finish = (event: PointerEvent) => {
    const current = gesture.current;
    gesture.current = null;
    event.currentTarget.releasePointerCapture(event.pointerId);
    if (!current) return;
    if (current.kind === 'move') {
      if (current.active && moving && moving.target !== moving.widget) onLayout(moveWidget(layout, moving.widget, layout.widgets.filter((_, index) => !layout.configs[index]!.Line).indexOf(moving.target)));
      setMoving(null);
      return;
    }
    if (draft) onLayout(draft);
    setDraft(null);
  };
  const begin = (event: PointerEvent, next: Gesture) => {
    event.currentTarget.setPointerCapture(event.pointerId);
    gesture.current = next;
  };
  const drag = (event: PointerEvent) => {
    const current = gesture.current;
    if (!current) return;
    if (current.kind === 'resize') setDraft(resizeBetween(current.base, current.left, current.right, designX(event.clientX) - current.startX, current.boxes));
    else if (current.kind === 'edge') setDraft(setEdge(current.base, current.side, current.edge + (designX(event.clientX) - current.startX) * (current.side === 'start' ? 1 : -1)));
    else {
      if (!current.active && Math.hypot(event.clientX - current.startX, event.clientY - current.startY) < dragThreshold) return;
      current.active = true;
      const x = designX(event.clientX);
      const target = row.reduce((best, item) => (Math.abs(item.box!.x + item.box!.width / 2 - x) < Math.abs(best.box!.x + best.box!.width / 2 - x) ? item : best)).widget;
      setMoving({ widget: current.widget, target, dx: event.clientX - current.startX });
    }
  };
  const key = (event: KeyboardEvent, widget: string) => {
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault();
      onSelect(widget);
    }
    if (!event.altKey || (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight')) return;
    event.preventDefault();
    const order = layout.widgets.filter((_, index) => !layout.configs[index]!.Line);
    onLayout(moveWidget(layout, widget, order.indexOf(widget) + (event.key === 'ArrowLeft' ? -1 : 1)));
  };

  const first = row[0];
  const last = row[row.length - 1];
  const handleStyle = (x: number): CSSProperties => ({ left: `${(x / design.width) * 100}%`, top: 0, bottom: 0 });

  return (
    <div className="stage-canvas relative select-none" ref={root}>
      <Stage layout={layout} scene={scene}>
        {layout.widgets.map((widget, index) => {
          const box = boxes[index];
          if (!box) return null;
          const isSelected = widget === selected;
          const isMoving = moving?.widget === widget;
          const target = moving && moving.target === widget && moving.widget !== widget;
          return (
            <div
              aria-label={labels[widget] ?? widget}
              aria-pressed={isSelected}
              className="stage-module"
              data-target={target ? 'true' : undefined}
              key={widget}
              onKeyDown={(event) => key(event, widget)}
              onPointerCancel={finish}
              onPointerDown={(event) => {
                onSelect(widget);
                if (!layout.configs[index]!.Line) begin(event, { kind: 'move', widget, startX: event.clientX, startY: event.clientY, active: false });
              }}
              onPointerMove={drag}
              onPointerUp={finish}
              role="button"
              style={{ ...positionOf(box, design), transform: isMoving ? `translateX(${moving.dx}px)` : undefined, opacity: isMoving ? 0.7 : 1, zIndex: isMoving ? 3 : 1 }}
              tabIndex={0}
            >
              <Glyph box={box} design={design.width} scene={scene} widget={widget} />
              <span className="stage-chip">
                <Icon name={widgetIcons[widget] ?? 'square'} size={11} />
                {labels[widget] ?? widget}
              </span>
            </div>
          );
        })}
        {row.slice(1).map((item, position) => {
          const before = row[position]!;
          return (
            <div
              aria-label={`Resize ${labels[before.widget] ?? before.widget} and ${labels[item.widget] ?? item.widget}`}
              className="stage-handle"
              key={item.widget}
              onPointerCancel={finish}
              onPointerDown={(event) => begin(event, { kind: 'resize', left: before.widget, right: item.widget, startX: designX(event.clientX), base: layout, boxes })}
              onPointerMove={drag}
              onPointerUp={finish}
              role="separator"
              style={handleStyle((before.box!.x + before.box!.width + item.box!.x) / 2)}
            />
          );
        })}
        {first && last && (['start', 'end'] as const).map((side) => {
          const item = side === 'start' ? first : last;
          return (
            <div
              aria-label={side === 'start' ? 'Left padding' : 'Right padding'}
              className="stage-handle"
              data-edge=""
              key={side}
              onPointerCancel={finish}
              onPointerDown={(event) => begin(event, { kind: 'edge', side, startX: designX(event.clientX), base: layout, edge: item.config.Edge })}
              onPointerMove={drag}
              onPointerUp={finish}
              role="separator"
              style={handleStyle(side === 'start' ? item.box!.x : item.box!.x + item.box!.width)}
            />
          );
        })}
      </Stage>
    </div>
  );
}
