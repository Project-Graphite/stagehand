import { Button, ColorSwatches, Kbd, Row, Slider } from './ui/index.ts';
import { useState } from 'react';
import { host, type LightCorrection, type Settings } from '../bridge/bridge.ts';
import { hotkeyLabel } from '../utils/format.ts';
import { endPreview } from '../bridge/livePreview.ts';
import { ledColours } from '../constants/palettes.ts';
import { useStore } from '../store/store.tsx';

export function Range({ label, value, min, max, step, format, onChange, onPreview, className = 'w-72' }: { className?: string; label: string; value: number; min: number; max: number; step: number; format: (value: number) => string; onChange: (value: number) => void; onPreview?: (value: number) => void }) {
  const [shown, setShown] = useState<number | null>(null);
  return (
    <div className={`flex items-center gap-4 ${className}`}>
      <Slider
        label={label}
        max={max}
        min={min}
        onCancel={
          onPreview &&
          (() => {
            setShown(null);
            endPreview(true);
          })
        }
        onChange={(next) => {
          setShown(next);
          onPreview?.(next);
        }}
        onCommit={(next) => {
          setShown(null);
          onChange(next);
        }}
        step={step}
        value={shown ?? value}
      />
      <span className="w-20 shrink-0 text-right font-mono text-small text-ink">{format(shown ?? value)}</span>
    </div>
  );
}

export const gainChannels = [
  { key: 'Red', letter: 'R' },
  { key: 'Green', letter: 'G' },
  { key: 'Blue', letter: 'B' },
] as const;

export function Warmth({ value, onChange, onPreview }: { value: number; onChange: (warmth: number) => void; onPreview?: (warmth: number) => void }) {
  const [shown, setShown] = useState<number | null>(null);
  return (
    <div className="flex w-72 items-center gap-3">
      <span className="text-small text-muted">Cooler</span>
      <Slider
        label="Colour correction"
        max={100}
        min={-100}
        onCancel={
          onPreview &&
          (() => {
            setShown(null);
            endPreview(true);
          })
        }
        onChange={(next) => {
          setShown(next);
          onPreview?.(next);
        }}
        onCommit={(next) => {
          setShown(null);
          onChange(next);
        }}
        step={5}
        value={shown ?? value}
      />
      <span className="text-small text-muted">Warmer</span>
    </div>
  );
}

export const noCorrection: LightCorrection = { Warmth: 0, Red: 100, Green: 100, Blue: 100 };

export const isCorrected = (light: LightCorrection) => light.Warmth !== 0 || gainChannels.some(({ key }) => light[key] !== 100);

export function CorrectionRows({ light, device, onChange, onPreview }: { light: LightCorrection; device: string; onChange: (patch: Partial<LightCorrection>) => void; onPreview?: (patch: Partial<LightCorrection>) => void }) {
  return (
    <>
      <Row hint={light.Warmth === 0 ? 'No correction' : `${light.Warmth > 0 ? 'Warmer' : 'Cooler'} by ${Math.abs(light.Warmth)}`} label="Warm or cool">
        <Warmth onChange={(Warmth) => onChange({ Warmth })} onPreview={onPreview && ((Warmth) => onPreview({ Warmth }))} value={light.Warmth} />
      </Row>
      {gainChannels.map(({ key }) => (
        <Row hint={key === 'Red' ? `Strength of each colour on the ${device.toLowerCase()}, to make its white match the case.` : undefined} key={key} label={key}>
          <Range format={(value) => `${value}%`} label={`${device} ${key.toLowerCase()} strength`} max={200} min={0} onChange={(value) => onChange({ [key]: value })} onPreview={onPreview && ((value) => onPreview({ [key]: value }))} step={5} value={light[key]} />
        </Row>
      ))}
    </>
  );
}

export function Swatches({ value, onChange }: { value: string; onChange: (color: string) => void }) {
  return <ColorSwatches colors={ledColours} custom={false} label="Lighting colour" onChange={onChange} value={value} />;
}

const modifierKeys = new Set(['Control', 'Alt', 'Shift', 'Meta']);

export function HotkeyField({ name }: { name: 'Lights' | 'Screens' | 'AllOff' }) {
  const { settings, setSettings } = useStore();
  const [capturing, setCapturing] = useState(false);
  const [error, setError] = useState('');
  const current = settings[`Hotkey${name}` as keyof Settings] as string;

  const capture = async (event: React.KeyboardEvent) => {
    if (!capturing) return;
    event.preventDefault();
    if (modifierKeys.has(event.key)) return;
    setCapturing(false);
    setError('');
    if (event.key === 'Escape') return;
    if (event.key === 'Backspace') return setSettings(await host.call('hotkey.clear', { name }));
    if (!event.ctrlKey && !event.altKey && !event.shiftKey && !event.metaKey) return setError('Use it with Ctrl, Alt, Shift or Win.');
    try {
      setSettings(await host.call('hotkey.set', { name, keyCode: event.keyCode, ctrl: event.ctrlKey, alt: event.altKey, shift: event.shiftKey, win: event.metaKey }));
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  return (
    <div className="grid justify-items-end gap-1">
      <Button onBlur={() => setCapturing(false)} onClick={() => setCapturing(true)} onKeyDown={capture} size="small" variant="secondary">
        {capturing ? (
          'Press keys…'
        ) : current ? (
          <span className="flex gap-1">
            {hotkeyLabel(current).map((part) => (
              <Kbd key={part}>{part}</Kbd>
            ))}
          </span>
        ) : (
          'Not set'
        )}
      </Button>
      {error && <p className="text-small text-danger">{error}</p>}
    </div>
  );
}
