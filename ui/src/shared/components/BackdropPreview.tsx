import type { CSSProperties } from 'react';
import { host, type Backdrop, type Scene } from '../bridge/bridge.ts';

const videoPattern = /\.(mp4|m4v|mov|wmv)$/i;

const plain = 'radial-gradient(60% 160% at 72% 35%, #1c1c21, #0d0e11)';
const cover = [
  'radial-gradient(40% 90% at 20% 80%, #e03a7c 0%, transparent 70%)',
  'radial-gradient(45% 100% at 78% 20%, #f7c23b 0%, transparent 70%)',
  'radial-gradient(50% 100% at 55% 100%, #1b6fe0 0%, transparent 75%)',
  '#241a33',
].join(',');
const wallpaper = 'linear-gradient(135deg, #0f3b4a 0%, #1f7a6e 45%, #4a2a6a 100%)';

export function scrimBackground(scrim: Scene['Scrim'], dim: number) {
  const alpha = (value: number) => Math.min(1, (value / 255) * dim).toFixed(3);
  if (scrim === 'None' || dim <= 0) return undefined;
  if (scrim === 'Flat') return `rgb(13 14 17 / ${alpha(160)})`;
  return `linear-gradient(to right, rgb(13 14 17 / ${alpha(185)}) 0%, rgb(13 14 17 / ${alpha(120)}) 32%, rgb(13 14 17 / ${alpha(120)}) 75%, rgb(13 14 17 / ${alpha(175)}) 100%)`;
}

export function BackdropPreview({ look, designWidth = 1920, className = '' }: { look: Backdrop; designWidth?: number; className?: string }) {
  const origin = `${look.MediaFocusX * 100}% ${look.MediaFocusY * 100}%`;
  const filter = [
    look.Blur > 0 ? `blur(calc(${look.Blur / 2} * 100cqw / ${designWidth}))` : '',
    look.Brightness !== 1 ? `brightness(${look.Brightness})` : '',
    look.Background === 'Cover' && look.Saturation !== 1 ? `saturate(${look.Saturation})` : '',
  ].filter(Boolean).join(' ');
  const style: CSSProperties = { filter: filter || undefined, inset: `calc(${look.Blur} * -2 * 100cqw / ${designWidth})` };
  const media = { objectFit: 'cover', objectPosition: origin, transform: `scale(${look.MediaZoom})`, transformOrigin: origin } satisfies CSSProperties;

  return (
    <div aria-hidden="true" className={`absolute inset-0 overflow-hidden bg-paper ${className}`}>
      {look.Background === 'Media' && look.MediaPath ? (
        <div className="absolute" style={style}>
          {videoPattern.test(look.MediaPath) ? (
            <video className="size-full" muted preload="metadata" src={`${host.mediaUrl(look.MediaPath)}#t=0.1`} style={media} />
          ) : (
            <img alt="" className="size-full" decoding="async" src={host.mediaUrl(look.MediaPath)} style={media} />
          )}
        </div>
      ) : (
        <div className="absolute" style={{ ...style, background: look.Background === 'Cover' ? cover : look.Background === 'Wallpaper' ? wallpaper : plain }} />
      )}
    </div>
  );
}
