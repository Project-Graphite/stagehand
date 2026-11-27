import Slider from '@mui/material/Slider';
import { Button, Kbd } from '@project-graphite/ui';
import { useState } from 'react';
import { host, type Settings } from '../bridge.ts';
import { hotkeyLabel } from '../format.ts';
import { useStore } from '../store.tsx';

export function Range({ label, value, min, max, step, format, onChange }: { label: string; value: number; min: number; max: number; step: number; format: (value: number) => string; onChange: (value: number) => void }) {
  const [shown, setShown] = useState<number | null>(null);
  return (
    <div className="flex w-72 items-center gap-4">
      <Slider
        aria-label={label}
        max={max}
        min={min}
        onChange={(_, next) => setShown(next as number)}
        onChangeCommitted={(_, next) => {
          setShown(null);
          onChange(next as number);
        }}
        size="small"
        step={step}
        value={shown ?? value}
      />
      <span className="w-20 shrink-0 text-right font-mono text-small text-ink">{format(shown ?? value)}</span>
    </div>
  );
}

const gameColors = ['#FF2D2D', '#FF7A00', '#FFD000', '#00E65A', '#00D9FF', '#2D6BFF', '#9B3DFF', '#FF2DAA', '#FFFFFF'];

export function Swatches({ value, onChange }: { value: string; onChange: (color: string) => void }) {
  return (
    <div className="flex flex-wrap gap-2.5" role="group" aria-label="Lighting colour">
      {gameColors.map((color) => (
        <button
          aria-label={color}
          aria-pressed={color === value}
          className="swatch"
          key={color}
          onClick={() => onChange(color)}
          style={{ background: color }}
          type="button"
        />
      ))}
    </div>
  );
}

const modifierKeys = new Set(['Control', 'Alt', 'Shift', 'Meta']);

export function HotkeyField({ name }: { name: 'Lights' | 'Screens' }) {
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
