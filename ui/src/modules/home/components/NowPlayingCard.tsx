import { Badge, Button, Slider } from '../../../shared/components/ui/index.ts';
import { useEffect, useRef, useState } from 'react';
import { host, type NowPlaying, type SpotifyRemote } from '../../../shared/bridge/bridge.ts';
import { clock, signed } from '../../../shared/utils/format.ts';
import { useNowPlaying } from '../../../shared/store/store.tsx';

const lyricsLabel: Record<string, [string, 'live' | 'wip' | 'muted']> = {
  Words: ['Word-synced lyrics', 'live'],
  Lines: ['Line-synced lyrics', 'live'],
  Unsynced: ['Unsynced lyrics', 'wip'],
  'Not found': ['No lyrics found', 'muted'],
  Searching: ['Finding lyrics', 'muted'],
};

const glyphs = {
  previous: 'M6 6h2v12H6zM9.5 12 18 18V6z',
  next: 'M16 6h2v12h-2zM6 18l8.5-6L6 6z',
  play: 'M8 5v14l11-7z',
  pause: 'M7 5h4v14H7zM13 5h4v14h-4z',
  shuffle: 'M10.59 9.17 5.41 4 4 5.41l5.17 5.17zM14.5 4l2.04 2.04L4 18.59 5.41 20 17.96 7.46 20 9.5V4zm.33 9.41-1.41 1.41 3.13 3.13L14.5 20H20v-5.5l-2.04 2.04z',
  repeat: 'M7 7h10v3l4-4-4-4v3H5v6h2zm10 10H7v-3l-4 4 4 4v-3h12v-6h-2z',
  repeatOne: 'M7 7h10v3l4-4-4-4v3H5v6h2V7zm10 10H7v-3l-4 4 4 4v-3h12v-6h-2v4zm-4-2V9h-1l-2 1v1h1.5v4H13z',
  heart: 'M16.5 3c-1.74 0-3.41.81-4.5 2.09C10.91 3.81 9.24 3 7.5 3 4.42 3 2 5.42 2 8.5c0 3.78 3.4 6.86 8.55 11.54L12 21.35l1.45-1.32C18.6 15.36 22 12.28 22 8.5 22 5.42 19.58 3 16.5 3zm-4.4 15.55-.1.1-.1-.1C7.14 14.24 4 11.39 4 8.5 4 6.5 5.5 5 7.5 5c1.54 0 3.04.99 3.57 2.36h1.87C13.46 5.99 14.96 5 16.5 5c2 0 3.5 1.5 3.5 3.5 0 2.89-3.14 5.74-7.9 10.05z',
  heartFilled: 'M12 21.35l-1.45-1.32C5.4 15.36 2 12.28 2 8.5 2 5.42 4.42 3 7.5 3c1.74 0 3.41.81 4.5 2.09C13.09 3.81 14.76 3 16.5 3 19.58 3 22 5.42 22 8.5c0 3.78-3.4 6.86-8.55 11.54L12 21.35z',
  speaker: 'M3 9v6h4l5 5V4L7 9zm13.5 3A4.5 4.5 0 0 0 14 8v8a4.5 4.5 0 0 0 2.5-4z',
};

function Glyph({ glyph, size = 20 }: { glyph: keyof typeof glyphs; size?: number }) {
  return (
    <svg aria-hidden="true" fill="currentColor" height={size} viewBox="0 0 24 24" width={size}>
      <path d={glyphs[glyph]} />
    </svg>
  );
}

function Transport({ glyph, label, onClick, primary, active }: { glyph: keyof typeof glyphs; label: string; onClick: () => void; primary?: boolean; active?: boolean }) {
  return (
    <button
      aria-label={label}
      aria-pressed={active}
      className={`grid place-items-center rounded-full transition-colors ${primary ? 'size-10 bg-ink text-paper hover:bg-ink/85' : `size-9 hover:bg-raised hover:text-ink ${active ? 'text-ink' : 'text-muted'}`}`}
      onClick={onClick}
      title={label}
      type="button"
    >
      <Glyph glyph={glyph} />
    </button>
  );
}

function Scrubber({ label, value, max, step, onCommit }: { label: string; value: number; max: number; step: number; onCommit: (value: number) => void }) {
  const [held, setHeld] = useState<number | null>(null);
  const release = useRef<number>(undefined);
  useEffect(() => () => window.clearTimeout(release.current), []);
  return (
    <Slider
      label={label}
      max={max}
      min={0}
      onChange={(next) => {
        window.clearTimeout(release.current);
        setHeld(next);
      }}
      onCommit={(next) => {
        onCommit(next);
        release.current = window.setTimeout(() => setHeld(null), 1500);
      }}
      step={step}
      value={held ?? value}
    />
  );
}

function Seek({ now }: { now: NowPlaying }) {
  return (
    <div className="flex items-center gap-3 font-mono text-micro text-muted">
      <span className="w-10 text-right">{clock(now.positionSeconds)}</span>
      <Scrubber label="Position" max={now.durationSeconds} onCommit={(seconds) => host.call('media.seek', { seconds })} step={1} value={now.positionSeconds} />
      <span className="w-10">{clock(now.durationSeconds)}</span>
    </div>
  );
}

function Volume({ level }: { level: number }) {
  return (
    <div className="flex w-44 items-center gap-2 text-muted">
      <Glyph glyph="speaker" size={18} />
      <Scrubber label="App volume" max={100} onCommit={(next) => host.call('media.volume', { level: next / 100 })} step={1} value={Math.round(level * 100)} />
    </div>
  );
}

function Like({ liked }: { liked: boolean }) {
  return (
    <Button aria-pressed={liked} size="small" variant="secondary" onClick={() => host.call('spotify.like', { liked: !liked })}>
      <span className="flex items-center gap-1.5">
        <Glyph glyph={liked ? 'heartFilled' : 'heart'} size={16} />
        {liked ? 'Liked' : 'Like'}
      </span>
    </Button>
  );
}

function UpNext({ queue }: { queue: SpotifyRemote['queue'] }) {
  if (!queue.length) return null;
  return (
    <div className="grid gap-2 border-t border-line-soft pt-3">
      <p className="text-small text-muted">Up next</p>
      <ul className="flex gap-4 overflow-hidden">
        {queue.map((queued, index) => (
          <li className="flex min-w-0 flex-1 items-center gap-3" key={`${queued.title}-${index}`}>
            {queued.cover ? <img alt="" className="size-9 shrink-0 rounded-(--radius-mark) object-cover" src={queued.cover} /> : <div className="size-9 shrink-0 rounded-(--radius-mark) bg-raised" />}
            <div className="min-w-0">
              <p className="truncate text-small text-ink">{queued.title}</p>
              <p className="truncate text-micro text-muted">{queued.artist}</p>
            </div>
          </li>
        ))}
      </ul>
    </div>
  );
}

export function NowPlayingCard() {
  const now = useNowPlaying();

  if (!now) {
    return (
      <div className="panel flex items-center gap-4 p-5">
        <div className="size-20 shrink-0 rounded-(--radius-panel) bg-raised" />
        <div>
          <p className="text-h2 text-ink">Nothing playing</p>
          <p className="text-small text-muted">Play something in Spotify, a browser or any media app.</p>
        </div>
      </div>
    );
  }

  const status = lyricsLabel[now.lyrics];
  const nudge = (step: number) => host.call('sync.nudge', { step });

  return (
    <div className="panel relative isolate overflow-hidden">
      {now.artwork && <img alt="" aria-hidden="true" className="absolute inset-0 -z-10 size-full scale-125 object-cover opacity-20 blur-3xl" src={now.artwork} />}
      <div className="grid gap-4 p-5">
        <div className="flex gap-5">
          {now.artwork ? (
            <img alt="" className="size-32 shrink-0 rounded-(--radius-panel) object-cover shadow-pop" src={now.artwork} />
          ) : (
            <div className="size-32 shrink-0 rounded-(--radius-panel) bg-raised" />
          )}
          <div className="grid min-w-0 flex-1 content-between gap-3">
            <div className="min-w-0">
              <p className="truncate text-title text-ink">{now.title}</p>
              <p className="truncate text-body text-muted">{[now.artist, now.album].filter(Boolean).join(' · ')}</p>
              {status && (
                <div className="mt-2">
                  <Badge tone={status[1]}>{[status[0], now.lyricsSource].filter(Boolean).join(' · ')}</Badge>
                </div>
              )}
            </div>
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div className="flex items-center gap-1">
                {now.shuffle !== null && <Transport active={now.shuffle} glyph="shuffle" label={now.shuffle ? 'Shuffle on' : 'Shuffle off'} onClick={() => host.call('media.control', { action: 'shuffle' })} />}
                <Transport glyph="previous" label="Previous" onClick={() => host.call('media.control', { action: 'previous' })} />
                <Transport glyph={now.playing ? 'pause' : 'play'} label={now.playing ? 'Pause' : 'Play'} onClick={() => host.call('media.control', { action: 'playPause' })} primary />
                <Transport glyph="next" label="Next" onClick={() => host.call('media.control', { action: 'next' })} />
                {now.repeat !== null && (
                  <Transport active={now.repeat !== 'None'} glyph={now.repeat === 'Track' ? 'repeatOne' : 'repeat'} label={{ None: 'Repeat off', List: 'Repeat all', Track: 'Repeat this song' }[now.repeat]} onClick={() => host.call('media.control', { action: 'repeat' })} />
                )}
              </div>
              <div className="flex items-center gap-4">
                {now.volume !== null && <Volume level={now.volume} />}
                {now.spotify && <Like liked={now.spotify.liked} />}
              </div>
            </div>
          </div>
        </div>
        {now.durationSeconds > 0 && <Seek now={now} />}
        {now.spotify && <UpNext queue={now.spotify.queue} />}
        {(now.lyrics === 'Words' || now.lyrics === 'Lines') && (
          <div className="flex flex-wrap items-center justify-between gap-3 border-t border-line-soft pt-3">
            <p className="text-small text-muted">
              Lyrics timing for this song: <span className="text-ink">{now.nudgeSeconds === 0 ? 'in sync' : signed(now.nudgeSeconds, 1, 's')}</span>
            </p>
            <div className="flex gap-2">
              <Button size="small" variant="secondary" onClick={() => nudge(0.1)}>
                Earlier
              </Button>
              <Button size="small" variant="secondary" onClick={() => nudge(-0.1)}>
                Later
              </Button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
