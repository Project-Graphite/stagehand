import { useEffect, useRef } from 'react';
import { host, type Rect } from '../bridge/bridge.ts';
import { useStore } from '../store/store.tsx';

function headerBottom() {
  return document.querySelector('.app-header')?.getBoundingClientRect().bottom ?? 0;
}

export function LivePreview() {
  const { app } = useStore();
  const frame = useRef<HTMLDivElement>(null);
  const screen = app.lyricsScreen;

  useEffect(() => {
    const element = frame.current;
    if (!element || !screen) return;
    let queued = 0;
    let placed = '';
    const send = (rect: Rect | null) => {
      const key = JSON.stringify(rect);
      if (key === placed) return;
      placed = key;
      host.call('preview.place', rect);
    };
    const place = () => {
      queued = 0;
      const box = element.getBoundingClientRect();
      const top = Math.max(box.top + 1, headerBottom());
      const bottom = Math.min(box.bottom - 1, window.innerHeight);
      if (bottom - top < 4) return send(null);
      const scale = window.devicePixelRatio;
      send({
        x: Math.round((box.left + 1) * scale),
        y: Math.round(top * scale),
        width: Math.round((box.width - 2) * scale),
        height: Math.round((bottom - top) * scale),
        clipTop: (top - box.top - 1) / (box.height - 2),
        clipBottom: (bottom - box.top - 1) / (box.height - 2),
      });
    };
    const schedule = () => {
      if (!queued) queued = requestAnimationFrame(place);
    };
    const observer = new ResizeObserver(schedule);
    observer.observe(element);
    observer.observe(document.body);
    window.addEventListener('scroll', schedule, true);
    window.addEventListener('resize', schedule);
    const settle = setInterval(schedule, 1000);
    schedule();
    return () => {
      observer.disconnect();
      window.removeEventListener('scroll', schedule, true);
      window.removeEventListener('resize', schedule);
      clearInterval(settle);
      cancelAnimationFrame(queued);
      host.call('preview.place', null);
    };
  }, [screen]);

  if (!screen) {
    return (
      <div className="live-frame grid aspect-[1920/464] place-items-center text-small text-muted">
        No lyrics screen found. Connect a second display, or pick one under Settings.
      </div>
    );
  }
  return (
    <div className="sticky top-(--header-height) z-10 -mx-1 bg-paper px-1 pt-2 pb-3">
      <div ref={frame} className="live-frame grid place-items-center text-small text-muted" style={{ aspectRatio: `${screen.width} / ${screen.height}` }}>
        The lyrics screen isn't showing
      </div>
    </div>
  );
}
