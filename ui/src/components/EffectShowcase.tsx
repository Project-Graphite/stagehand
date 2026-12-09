import { Banner, Button } from './ui/index.ts';
import { useEffect, useRef, useState } from 'react';

export interface Showcase<T> {
  playing: T | null;
  error: string;
  start: () => Promise<void>;
  stop: () => Promise<void>;
}

export function useShowcase<T>(items: T[], seconds: number, show: (item: T) => Promise<unknown>, restore: () => Promise<unknown>): Showcase<T> {
  const [playing, setPlaying] = useState<T | null>(null);
  const [error, setError] = useState('');
  const run = useRef(0);
  const active = useRef(false);
  const latestRestore = useRef(restore);
  latestRestore.current = restore;
  const restoring = useRef<Promise<unknown>>(Promise.resolve());

  const stop = async () => {
    run.current += 1;
    setPlaying(null);
    if (!active.current) return;
    active.current = false;
    const restored = latestRestore.current();
    restoring.current = restored.catch(() => undefined);
    await restored;
  };

  const start = async () => {
    const id = ++run.current;
    await restoring.current;
    if (run.current !== id) return;
    active.current = true;
    setError('');
    try {
      for (const item of items) {
        setPlaying(item);
        await show(item);
        await new Promise((resolve) => setTimeout(resolve, seconds * 1000));
        if (run.current !== id) return;
      }
      await stop();
    } catch (failure) {
      setError((failure as Error).message);
      await stop();
    }
  };

  useEffect(() => () => void stop(), []);

  return { playing, error, start, stop };
}

export function ShowcaseControls<T>({ showcase, items, seconds, describe }: { showcase: Showcase<T>; items: T[]; seconds: number; describe: (item: T) => string }) {
  const { playing, error, start, stop } = showcase;
  return (
    <>
      {error && <Banner tone="danger">{error}</Banner>}
      <div className="panel-row flex flex-wrap items-center justify-between gap-3">
        <p className="text-small text-muted">{playing === null ? `Plays each one for ${seconds} seconds, then puts yours back. Click a tile to keep it.` : `Playing ${describe(playing)}, ${items.indexOf(playing) + 1} of ${items.length}`}</p>
        <Button icon={playing === null ? 'play' : 'square'} onClick={playing === null ? start : stop} size="small">
          {playing === null ? 'Preview all' : 'Stop'}
        </Button>
      </div>
    </>
  );
}
