import './lighting.css';
import { previewKind, rainbowStops, type PreviewKind } from '../utils/lighting.ts';

const dark = '#0b0c0f';
const gradient = (colours: string[]) => `linear-gradient(90deg, ${colours.join(', ')})`;
const dots = Array.from({ length: 14 }, (_, index) => index);

export function EffectStrip({ effect, look, colours, live, size = 'small' }: { effect?: number; look?: PreviewKind; colours: string[]; live?: boolean; size?: 'small' | 'large' | 'thin' }) {
  const kind = look ?? previewKind(effect ?? 0);
  const palette = colours.length > 0 ? colours : rainbowStops;
  const first = palette[0]!;
  const second = palette[1] ?? first;
  return (
    <div aria-hidden="true" className="fx" data-live={live} data-size={size}>
      {kind === 'rainbow' && <div className="fx-fill fx-flow" style={{ background: gradient(rainbowStops) }} />}
      {kind === 'morph' && <div className="fx-fill fx-morph" style={{ background: gradient([rainbowStops[0]!, rainbowStops[2]!]) }} />}
      {kind === 'solid' && <div className="fx-fill" style={{ background: first }} />}
      {kind === 'pulse' && <div className="fx-fill fx-pulse" style={{ background: gradient(palette.length > 1 ? palette : [first, first]) }} />}
      {kind === 'flow' && <div className="fx-fill fx-flow" style={{ background: gradient(palette.length === 1 ? [dark, first, dark, first, dark] : [...palette, first]) }} />}
      {kind === 'meteor' && <div className="fx-head" style={{ background: gradient(['transparent', ...palette]) }} />}
      {kind === 'sparkle' &&
        dots.map((index) => (
          <span className="fx-dot" key={index} style={{ left: `${index * 7.2 + 1}%`, background: colours.length > 0 ? palette[index % palette.length] : rainbowStops[index % 6], ['--delay' as string]: `${((index * 7) % 14) * 0.12}s` }} />
        ))}
      {kind === 'glitch' && (
        <>
          <div className="fx-fill fx-glitch-base" style={{ background: first }} />
          <div className="fx-head fx-glitch-head" style={{ background: gradient(['transparent', second]) }} />
          <div className="fx-head fx-glitch-echo" style={{ background: gradient(['transparent', second]) }} />
          <div className="fx-glitch-tear" style={{ background: second }} />
          <div className="fx-fill fx-glitch-flash" style={{ background: palette[2] ?? second }} />
        </>
      )}
      {kind === 'ripple' && (
        <>
          <div className="fx-fill" style={{ background: first }} />
          <div className="fx-ring" style={{ background: `radial-gradient(closest-side, ${second}, transparent)` }} />
        </>
      )}
    </div>
  );
}
