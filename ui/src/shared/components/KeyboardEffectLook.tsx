import { EffectStrip } from './EffectStrip.tsx';
import type { PreviewKind } from '../utils/lighting.ts';

const dark = '#0b0c0f';

const al80Effects: { name: string; look: PreviewKind; colours: (colour: string) => string[] }[] = [
  { name: 'Solid colour', look: 'solid', colours: (colour) => [colour] },
  { name: 'Breathing', look: 'pulse', colours: (colour) => [colour, dark] },
  { name: 'Brightness band', look: 'flow', colours: (colour) => [colour] },
  { name: 'Cycle all', look: 'morph', colours: () => [] },
  { name: 'Cycle left/right', look: 'rainbow', colours: () => [] },
  { name: 'Cycle up/down', look: 'rainbow', colours: () => [] },
  { name: 'Rainbow chevron', look: 'rainbow', colours: () => [] },
  { name: 'Cycle out/in', look: 'rainbow', colours: () => [] },
  { name: 'Cycle out/in dual', look: 'rainbow', colours: () => [] },
  { name: 'Cycle pinwheel', look: 'rainbow', colours: () => [] },
  { name: 'Cycle spiral', look: 'rainbow', colours: () => [] },
  { name: 'Dual beacon', look: 'meteor', colours: (colour) => [colour] },
  { name: 'Rainbow beacon', look: 'meteor', colours: () => [] },
  { name: 'Typing heatmap', look: 'sparkle', colours: () => ['#0A84FF', '#30D158', '#FFD60A', '#FF3B30'] },
  { name: 'Digital rain', look: 'meteor', colours: () => ['#30D158'] },
  { name: 'Reactive', look: 'ripple', colours: (colour) => [dark, colour] },
  { name: 'Reactive nexus', look: 'ripple', colours: (colour) => [dark, colour] },
  { name: 'Splash', look: 'ripple', colours: () => [dark, '#BF5AF2'] },
  { name: 'Solid splash', look: 'ripple', colours: (colour) => [dark, colour] },
];

export const effectCount = al80Effects.length;

export const effectName = (effect: number) => (effect === 0 ? 'Off' : (al80Effects[effect - 1]?.name ?? `Effect ${effect}`));

export function EffectLook({ effect, colour, live, size }: { effect: number; colour: string; live: boolean; size?: 'thin' }) {
  const known = al80Effects[effect - 1];
  if (known) return <EffectStrip colours={known.colours(colour)} live={live} look={known.look} size={size} />;
  return (
    <span className="grid h-6 place-items-center rounded-md font-mono text-small text-muted" style={{ background: dark }}>
      {effect === 0 ? 'off' : effect}
    </span>
  );
}
