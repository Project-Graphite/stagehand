import { useState, type ReactNode } from 'react';
import { Button, ColorSwatches, SegmentedControl, Slider, Switch } from './ui/index.ts';

export function Field({ label, hint, favourite, children }: { label: ReactNode; hint?: ReactNode; favourite?: string; children: ReactNode }) {
  return (
    <div data-fav={favourite} className="flex min-h-9 flex-wrap items-center justify-between gap-x-4 gap-y-1">
      <div className="min-w-0">
        <div className="text-small text-ink">{label}</div>
        {hint && <div className="text-micro text-muted">{hint}</div>}
      </div>
      <div className="flex max-w-full items-center gap-2">{children}</div>
    </div>
  );
}

export function SliderField({ label, hint, favourite, value, min, max, step, format, onChange }: { label: string; hint?: ReactNode; favourite?: string; value: number; min: number; max: number; step: number; format: (value: number) => string; onChange: (value: number) => void }) {
  const [shown, setShown] = useState<number | null>(null);
  return (
    <Field favourite={favourite} hint={hint} label={label}>
      <div className="w-36">
        <Slider
          label={label}
          max={max}
          min={min}
          onChange={setShown}
          onCommit={(next) => {
            setShown(null);
            onChange(next);
          }}
          step={step}
          value={shown ?? value}
        />
      </div>
      <span className="w-12 shrink-0 text-right font-mono text-small text-ink">{format(shown ?? value)}</span>
    </Field>
  );
}

export function SwitchField({ label, hint, checked, onChange }: { label: string; hint?: ReactNode; checked: boolean; onChange: (checked: boolean) => void }) {
  return (
    <Field hint={hint} label={label}>
      <Switch checked={checked} label={label} onChange={onChange} />
    </Field>
  );
}

export function ChoiceField<T extends string>({ label, hint, favourite, options, value, onChange }: { label: string; hint?: ReactNode; favourite?: string; options: { value: T; label: ReactNode }[]; value: T; onChange: (value: T) => void }) {
  return (
    <Field favourite={favourite} hint={hint} label={label}>
      <SegmentedControl label={label} onChange={onChange} options={options} value={value} />
    </Field>
  );
}

const palette = ['#FFFFFF', '#FFD27A', '#FF7A59', '#FF5C8A', '#C58BFF', '#6EA8FF', '#4FE3C1', '#9BE564'];

export function ColourField({ label, hint, value, onChange, autoLabel = 'Automatic' }: { label: string; hint?: ReactNode; value: string; onChange: (value: string) => void; autoLabel?: string }) {
  return (
    <Field hint={hint} label={label}>
      <ColorSwatches colors={palette} label={label} onChange={onChange} value={value} />
      <Button disabled={!value} onClick={() => onChange('')} size="small" variant="text">
        {autoLabel}
      </Button>
    </Field>
  );
}

export const percent = (value: number) => `${Math.round(value * 100)}%`;
export const pixels = (value: number) => `${Math.round(value)} px`;
export const times = (value: number) => `${value.toFixed(2).replace(/0$/, '')}×`;
