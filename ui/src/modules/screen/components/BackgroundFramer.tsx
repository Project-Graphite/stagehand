import { Button } from '../../../shared/components/ui/index.ts';
import { useEffect, useRef, useState } from 'react';
import { host, type Backdrop } from '../../../shared/bridge/bridge.ts';
import { useStore } from '../../../shared/store/store.tsx';

const maxZoom = 4;
const videoPattern = /\.(mp4|m4v|mov|wmv)$/i;

function clamp(value: number, min: number, max: number) {
  return Math.min(max, Math.max(min, value));
}

export function BackgroundFramer({ value, onChange }: { value: Backdrop; onChange: (patch: Partial<Backdrop>) => void }) {
  const { app } = useStore();
  const frame = useRef<HTMLDivElement>(null);
  const [natural, setNatural] = useState<{ width: number; height: number } | null>(null);
  const [box, setBox] = useState({ width: 0, height: 0 });
  const [view, setView] = useState({ zoom: value.MediaZoom, x: value.MediaFocusX, y: value.MediaFocusY });
  const drag = useRef<{ x: number; y: number } | null>(null);
  const wheelTimer = useRef<ReturnType<typeof setTimeout>>(undefined);
  const path = value.MediaPath;
  const screen = app.lyricsScreen ?? { width: 1920, height: 464 };

  useEffect(() => setView({ zoom: value.MediaZoom, x: value.MediaFocusX, y: value.MediaFocusY }), [value.MediaZoom, value.MediaFocusX, value.MediaFocusY]);
  useEffect(() => setNatural(null), [path]);
  useEffect(() => {
    const element = frame.current;
    if (!element) return;
    const observer = new ResizeObserver(([entry]) => entry && setBox({ width: entry.contentRect.width, height: entry.contentRect.height }));
    observer.observe(element);
    const zoom = (event: WheelEvent) => {
      event.preventDefault();
      setView((current) => {
        const next = { ...current, zoom: clamp(current.zoom * (event.deltaY < 0 ? 1.1 : 1 / 1.1), 1, maxZoom) };
        commitLater.current(next);
        return next;
      });
    };
    element.addEventListener('wheel', zoom, { passive: false });
    return () => {
      observer.disconnect();
      element.removeEventListener('wheel', zoom);
    };
  }, []);

  const scale = natural ? Math.max(box.width / natural.width, box.height / natural.height) * view.zoom : 1;
  const width = natural ? natural.width * scale : 0;
  const height = natural ? natural.height * scale : 0;
  const filter = [value.Blur > 0 ? `blur(${(value.Blur / 2) * (box.width / screen.width)}px)` : '', value.Brightness !== 1 ? `brightness(${value.Brightness})` : ''].filter(Boolean).join(' ');
  const style = { width, height, left: (box.width - width) * view.x, top: (box.height - height) * view.y, filter: filter || undefined };

  const commit = (next: typeof view) => onChange({ MediaZoom: Math.round(next.zoom * 100) / 100, MediaFocusX: Math.round(next.x * 10000) / 10000, MediaFocusY: Math.round(next.y * 10000) / 10000 });
  const commitLater = useRef(commit);
  commitLater.current = (next: typeof view) => {
    clearTimeout(wheelTimer.current);
    wheelTimer.current = setTimeout(() => commit(next), 150);
  };

  const pan = (dx: number, dy: number) =>
    setView((current) => ({
      ...current,
      x: width - box.width > 0.5 ? clamp(current.x - dx / (width - box.width), 0, 1) : current.x,
      y: height - box.height > 0.5 ? clamp(current.y - dy / (height - box.height), 0, 1) : current.y,
    }));

  const media = path && (videoPattern.test(path)
    ? <video autoPlay loop muted onLoadedMetadata={(event) => setNatural({ width: event.currentTarget.videoWidth, height: event.currentTarget.videoHeight })} src={host.mediaUrl(path)} style={style} />
    : <img alt="" onLoad={(event) => setNatural({ width: event.currentTarget.naturalWidth, height: event.currentTarget.naturalHeight })} src={host.mediaUrl(path)} style={style} />);

  return (
    <div className="grid gap-3">
      <div
        className="framer"
        onPointerDown={(event) => {
          drag.current = { x: event.clientX, y: event.clientY };
          event.currentTarget.setPointerCapture(event.pointerId);
        }}
        onPointerMove={(event) => {
          if (!drag.current) return;
          pan(event.clientX - drag.current.x, event.clientY - drag.current.y);
          drag.current = { x: event.clientX, y: event.clientY };
        }}
        onPointerUp={() => {
          drag.current = null;
          commit(view);
        }}
        ref={frame}
        style={{ aspectRatio: `${screen.width} / ${screen.height}` }}
      >
        {media}
      </div>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="text-small text-muted">{path ? 'Drag to frame it, scroll to zoom.' : 'No file chosen, so the default gradient is used.'}</p>
        <div className="flex gap-2">
          {path && (
            <Button size="small" variant="text" onClick={() => onChange({ MediaZoom: 1, MediaFocusX: 0.5, MediaFocusY: 0.5 })}>
              Reset framing
            </Button>
          )}
          {path && (
            <Button size="small" variant="text" onClick={() => onChange({ MediaPath: '' })}>
              Remove
            </Button>
          )}
          <Button
            icon="upload"
            size="small"
            variant="secondary"
            onClick={async () => {
              const chosen = await host.call('background.choose');
              if (chosen) onChange({ MediaPath: chosen, MediaZoom: 1, MediaFocusX: 0.5, MediaFocusY: 0.5 });
            }}
          >
            Choose image or video
          </Button>
        </div>
      </div>
    </div>
  );
}
