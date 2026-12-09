import './lighting.css';
import type { ReactNode } from 'react';
import type { ThemeKeyboard, ThemeMic } from '../bridge/bridge.ts';
import { ledColours } from '../constants/palettes.ts';
import { Range } from './Controls.tsx';
import { EffectStrip } from './EffectStrip.tsx';
import { EffectLook, effectCount, effectName } from './KeyboardEffectLook.tsx';
import { ColorSwatches, Icon, OptionGrid, OptionTile, SegmentedControl, Toggle } from './ui/index.ts';

const hatch = 'repeating-linear-gradient(135deg, var(--color-line) 0 6px, var(--color-line-soft) 6px 12px)';
const followColours = ['#00D7FF', '#9B3DFF', '#FF2DAA'];

export const newKeyboardLook = (): ThemeKeyboard => ({ Mode: 'Own', Effect: 1, Speed: 50, Colour: '#9B3DFF', Brightness: 100, FollowGlitch: true, FollowMusic: true });

export const newMicLook = (): ThemeMic => ({ Mode: 'Colour', Colour: '#9B3DFF', Brightness: 100, FollowGlitch: true, FollowMusic: true });

export function keyboardSummary(look: ThemeKeyboard) {
  return look.Mode === 'Case' ? 'Keyboard follows the case' : `Keyboard ${effectName(look.Effect).toLowerCase()}`;
}

export function micSummary(look: ThemeMic) {
  return look.Mode === 'Off' ? "Mic's own lighting" : look.Mode === 'Case' ? 'Mic follows the case' : 'Mic one colour';
}

export function KeyboardLookTile({ look }: { look: ThemeKeyboard }) {
  return (
    <span className="flex items-center gap-1.5 text-micro text-muted" title={keyboardSummary(look)}>
      <Icon name="keyboard" size={14} />
      <span className="min-w-0 flex-1">{look.Mode === 'Case' ? <EffectStrip colours={followColours} look="flow" size="thin" /> : <EffectLook colour={look.Colour} effect={look.Effect} live={false} size="thin" />}</span>
    </span>
  );
}

export function MicLookTile({ look }: { look: ThemeMic }) {
  return (
    <span className="flex items-center gap-1.5 text-micro text-muted" title={micSummary(look)}>
      <Icon name="mic" size={14} />
      <span className="min-w-0 flex-1">
        {look.Mode === 'Off' ? <div className="fx" data-size="thin" style={{ background: hatch }} /> : <EffectStrip colours={look.Mode === 'Case' ? followColours : [look.Colour]} look={look.Mode === 'Case' ? 'flow' : 'solid'} size="thin" />}
      </span>
    </span>
  );
}

function Line({ label, hint, children }: { label: string; hint?: string; children: ReactNode }) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-1.5">
      <div className="min-w-0">
        <p className="text-small">{label}</p>
        {hint && <p className="text-micro text-muted">{hint}</p>}
      </div>
      {children}
    </div>
  );
}

function Brightness({ label, value, onChange }: { label: string; value: number; onChange: (value: number) => void }) {
  return (
    <Line label="Brightness">
      <Range format={(percent) => `${percent}%`} label={label} max={100} min={0} onChange={onChange} step={5} value={value} />
    </Line>
  );
}

function FollowToggles({ look, onChange }: { look: { FollowGlitch: boolean; FollowMusic: boolean }; onChange: (patch: { FollowGlitch?: boolean; FollowMusic?: boolean }) => void }) {
  return (
    <>
      <Toggle checked={look.FollowGlitch} description="Flashes and strobes land on the device with the case." label="Follow the glitch effect" onChange={(FollowGlitch) => onChange({ FollowGlitch })} />
      <Toggle checked={look.FollowMusic} description="Pulses to the beat in the music sync colour." label="Follow music sync" onChange={(FollowMusic) => onChange({ FollowMusic })} />
    </>
  );
}

export function KeyboardLookFields({ look, onChange }: { look: ThemeKeyboard; onChange: (look: ThemeKeyboard) => void }) {
  const set = (patch: Partial<ThemeKeyboard>) => onChange({ ...look, ...patch });
  return (
    <div className="grid gap-3">
      <SegmentedControl
        label="Keyboard lighting"
        onChange={(Mode) => set({ Mode })}
        options={[
          { value: 'Own', label: 'Own lighting' },
          { value: 'Case', label: 'Follow the case' },
        ]}
        value={look.Mode}
      />
      {look.Mode === 'Own' ? (
        <>
          <OptionGrid min="6.5rem">
            {Array.from({ length: effectCount + 1 }, (_, effect) => (
              <OptionTile key={effect} label={effectName(effect)} onSelect={() => set({ Effect: effect })} selected={look.Effect === effect}>
                <EffectLook colour={look.Colour} effect={effect} live={false} />
              </OptionTile>
            ))}
          </OptionGrid>
          <Line hint="For the effects that take a colour." label="Colour">
            <ColorSwatches colors={ledColours} label="Keyboard colour" onChange={(Colour) => set({ Colour })} value={look.Colour} />
          </Line>
          <Line label="Speed">
            <Range format={(value) => `${value}%`} label="Keyboard effect speed" max={100} min={0} onChange={(Speed) => set({ Speed })} step={5} value={look.Speed} />
          </Line>
        </>
      ) : (
        <FollowToggles look={look} onChange={(patch) => set(patch)} />
      )}
      <Brightness label="Keyboard brightness" onChange={(Brightness) => set({ Brightness })} value={look.Brightness} />
    </div>
  );
}

export function MicLookFields({ look, onChange }: { look: ThemeMic; onChange: (look: ThemeMic) => void }) {
  const set = (patch: Partial<ThemeMic>) => onChange({ ...look, ...patch });
  return (
    <div className="grid gap-3">
      <SegmentedControl
        label="Mic lighting"
        onChange={(Mode) => set({ Mode })}
        options={[
          { value: 'Off', label: "Mic's own" },
          { value: 'Colour', label: 'Own colour' },
          { value: 'Case', label: 'Follow the case' },
        ]}
        value={look.Mode}
      />
      {look.Mode === 'Colour' && (
        <Line label="Colour">
          <ColorSwatches colors={ledColours} label="Mic colour" onChange={(Colour) => set({ Colour })} value={look.Colour} />
        </Line>
      )}
      {look.Mode === 'Case' && <FollowToggles look={look} onChange={(patch) => set(patch)} />}
      {look.Mode !== 'Off' && <Brightness label="Mic brightness" onChange={(Brightness) => set({ Brightness })} value={look.Brightness} />}
    </div>
  );
}
