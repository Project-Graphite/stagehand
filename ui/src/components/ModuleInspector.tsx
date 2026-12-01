import { useEffect, useState, type ReactNode } from 'react';
import type { Scene, SceneOptions, WidgetAlign, WidgetPlacement } from '../bridge.ts';
import { baseHeight, baseWidth, widgetIcons } from '../scenes.ts';
import { useStore } from '../store.tsx';
import { ChoiceField, Field, pixels, SliderField, SwitchField } from './Field.tsx';
import { Button, Icon, SegmentedControl, type IconName } from './ui/index.ts';
import { WeatherSetup } from './WeatherSetup.tsx';

type Patch = (patch: Partial<SceneOptions>) => void;
export type Order = 'back' | 'backward' | 'forward' | 'front';

function Group({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="grid gap-0.5 border-t border-line-soft pt-3">
      <h3 className="mono-sm pb-1 text-faint">{title}</h3>
      {children}
    </div>
  );
}

function ClockOptions({ options, set }: { options: SceneOptions; set: Patch }) {
  return (
    <>
      <ChoiceField label="Hours" onChange={(value) => set({ ClockHour24: value === '24' })} options={[{ value: '24', label: '24 h' }, { value: '12', label: '12 h' }]} value={options.ClockHour24 ? '24' : '12'} />
      <SwitchField checked={options.ClockSeconds} label="Seconds" onChange={(ClockSeconds) => set({ ClockSeconds })} />
      <SwitchField checked={options.ClockDate} label="Date" onChange={(ClockDate) => set({ ClockDate })} />
      {options.ClockDate && <ChoiceField label="Date format" onChange={(ClockDateStyle) => set({ ClockDateStyle })} options={[{ value: 'Full', label: 'Saturday 28 November' }, { value: 'Short', label: 'Sat 28 Nov' }, { value: 'Numeric', label: 'Numbers' }]} value={options.ClockDateStyle} />}
      <ChoiceField label="Weight" onChange={(ClockWeight) => set({ ClockWeight })} options={[{ value: 'Light', label: 'Light' }, { value: 'Regular', label: 'Regular' }, { value: 'Bold', label: 'Bold' }]} value={options.ClockWeight} />
    </>
  );
}

function PcOptions({ options, set }: { options: SceneOptions; set: Patch }) {
  return (
    <>
      <SwitchField checked={options.PcCpu} label="Processor" onChange={(PcCpu) => set({ PcCpu })} />
      <SwitchField checked={options.PcGpu} label="Graphics card" onChange={(PcGpu) => set({ PcGpu })} />
      <SwitchField checked={options.PcVram} label="Video memory" onChange={(PcVram) => set({ PcVram })} />
      <SwitchField checked={options.PcRam} label="Memory" onChange={(PcRam) => set({ PcRam })} />
      <ChoiceField label="Style" onChange={(PcStyle) => set({ PcStyle })} options={[{ value: 'Auto', label: 'Auto' }, { value: 'Tiles', label: 'Tiles' }, { value: 'Bars', label: 'Bars' }, { value: 'Compact', label: 'Compact' }]} value={options.PcStyle} />
      <SwitchField checked={options.PcDetails} hint="Clock speed, temperature, sizes" label="Details" onChange={(PcDetails) => set({ PcDetails })} />
    </>
  );
}

function CoverOptions({ options, set }: { options: SceneOptions; set: Patch }) {
  return (
    <>
      <SliderField format={pixels} label="Corners" max={90} min={0} onChange={(CoverRadius) => set({ CoverRadius })} step={2} value={options.CoverRadius} />
      <SwitchField checked={options.CoverShadow} label="Shadow" onChange={(CoverShadow) => set({ CoverShadow })} />
      <SwitchField checked={options.CoverTitle} label="Song title" onChange={(CoverTitle) => set({ CoverTitle })} />
      <SwitchField checked={options.CoverArtist} label="Artist" onChange={(CoverArtist) => set({ CoverArtist })} />
    </>
  );
}

function DetailsOptions({ options, set }: { options: SceneOptions; set: Patch }) {
  return (
    <>
      <SwitchField checked={options.DetailsProgress} label="Progress" onChange={(DetailsProgress) => set({ DetailsProgress })} />
      <SwitchField checked={options.DetailsAlbum} label="Album" onChange={(DetailsAlbum) => set({ DetailsAlbum })} />
      <SwitchField checked={options.DetailsTrack} label="Track number" onChange={(DetailsTrack) => set({ DetailsTrack })} />
    </>
  );
}

function WeatherOptions({ options, set }: { options: SceneOptions; set: Patch }) {
  return (
    <>
      <SwitchField checked={options.WeatherCondition} label="Conditions" onChange={(WeatherCondition) => set({ WeatherCondition })} />
      <SwitchField checked={options.WeatherRange} label="High and low" onChange={(WeatherRange) => set({ WeatherRange })} />
      <div className="pt-3">
        <WeatherSetup />
      </div>
    </>
  );
}

const horizontalAligns: { value: Exclude<WidgetAlign, ''>; label: string; icon: IconName }[] = [
  { value: 'Start', label: 'Left', icon: 'align-left' },
  { value: 'Center', label: 'Centre', icon: 'align-center' },
  { value: 'End', label: 'Right', icon: 'align-right' },
];

const verticalAligns: typeof horizontalAligns = [
  { value: 'Start', label: 'Top', icon: 'align-top' },
  { value: 'Center', label: 'Middle', icon: 'align-middle' },
  { value: 'End', label: 'Bottom', icon: 'align-bottom' },
];

function AlignField({ label, choices, value, onChange }: { label: string; choices: typeof horizontalAligns; value: Exclude<WidgetAlign, ''>; onChange: (value: Exclude<WidgetAlign, ''>) => void }) {
  return (
    <Field label={label}>
      <SegmentedControl
        label={label}
        onChange={onChange}
        options={choices.map((choice) => ({
          value: choice.value,
          label: (
            <span className="grid place-items-center" title={choice.label}>
              <Icon name={choice.icon} size={16} />
              <span className="sr-only">{choice.label}</span>
            </span>
          ),
        }))}
        value={value}
      />
    </Field>
  );
}

function NumberField({ label, value, min, max, unit, onChange }: { label: string; value: number; min: number; max: number; unit: string; onChange: (value: number) => void }) {
  const [draft, setDraft] = useState(String(Math.round(value)));
  useEffect(() => setDraft(String(Math.round(value))), [value]);
  const commit = () => {
    const next = Math.min(max, Math.max(min, Math.round(Number(draft))));
    if (Number.isFinite(next) && next !== Math.round(value)) onChange(next);
    else setDraft(String(Math.round(value)));
  };
  return (
    <label className="grid gap-1">
      <span className="text-micro text-muted">{label}</span>
      <span className="field flex items-center gap-1" data-size="small">
        <input aria-label={label} className="w-full min-w-0 bg-transparent font-mono text-small text-ink outline-none" inputMode="numeric" max={max} min={min} onBlur={commit} onChange={(event) => setDraft(event.target.value)} onKeyDown={(event) => event.key === 'Enter' && event.currentTarget.blur()} type="number" value={draft} />
        <span className="text-micro text-faint">{unit}</span>
      </span>
    </label>
  );
}

const lyricSizes: { value: Scene['LyricSize']; label: string }[] = [
  { value: 'Inherit', label: 'Same as other scenes' },
  { value: 'S', label: 'S' },
  { value: 'M', label: 'M' },
  { value: 'L', label: 'L' },
  { value: 'XL', label: 'XL' },
];

const notes: Record<string, string> = {
  lyrics: 'Colours, spacing and animation are under Lyrics look, and apply in every scene.',
  songline: 'Shows the song and its current line in one row.',
};

const orders: { value: Order; label: string }[] = [
  { value: 'back', label: 'To back' },
  { value: 'backward', label: 'Back one' },
  { value: 'forward', label: 'Up one' },
  { value: 'front', label: 'To front' },
];

export function ModuleInspector({ scene, item, first, last, onPlacement, onOrder, onRemove, onOptions, onScene }: { scene: Scene; item: WidgetPlacement; first: boolean; last: boolean; onPlacement: (patch: Partial<WidgetPlacement>) => void; onOrder: (order: Order) => void; onRemove: () => void; onOptions: Patch; onScene: (patch: Partial<Scene>) => void }) {
  const { app } = useStore();
  const widget = item.Widget;
  const label = app.widgets.find((candidate) => candidate.id === widget)?.label ?? widget;
  const options = scene.Options;

  return (
    <div className="grid content-start gap-3">
      <div className="flex items-center justify-between gap-3">
        <div className="flex min-w-0 items-center gap-2.5">
          <span className="grid size-8 shrink-0 place-items-center rounded-field bg-raised text-accent">
            <Icon name={widgetIcons[widget] ?? 'square'} size={16} />
          </span>
          <h3 className="truncate text-h3">{label}</h3>
        </div>
        <Button icon="trash" onClick={onRemove} size="small" variant="text">
          Remove
        </Button>
      </div>

      {notes[widget] && <p className="text-small text-muted">{notes[widget]}</p>}

      <Group title="Size and position">
        <div className="grid grid-cols-2 gap-2 pb-2">
          <NumberField label="Left" max={baseWidth - item.Width} min={0} onChange={(X) => onPlacement({ X })} unit="px" value={item.X} />
          <NumberField label="Top" max={baseHeight - item.Height} min={0} onChange={(Y) => onPlacement({ Y })} unit="px" value={item.Y} />
          <NumberField label="Width" max={baseWidth - item.X} min={40} onChange={(Width) => onPlacement({ Width })} unit="px" value={item.Width} />
          <NumberField label="Height" max={baseHeight - item.Y} min={40} onChange={(Height) => onPlacement({ Height })} unit="px" value={item.Height} />
          <NumberField label="Scale" max={300} min={25} onChange={(scale) => onPlacement({ Scale: scale / 100 })} unit="%" value={item.Scale * 100} />
        </div>
        <p className="pb-1 text-micro text-muted">Scale sets how big the content is. It never grows past its box: make the box bigger for more.</p>
        <Field label="Layer">
          <div className="flex gap-1">
            {orders.map((order) => (
              <Button disabled={order.value === 'back' || order.value === 'backward' ? first : last} key={order.value} onClick={() => onOrder(order.value)} size="small" variant="secondary">
                {order.label}
              </Button>
            ))}
          </div>
        </Field>
      </Group>

      {widget === 'lyrics' && <ChoiceField hint="Overrides the size from Lyrics look in this scene only." label="Lyrics size" onChange={(LyricSize) => onScene({ LyricSize })} options={lyricSizes} value={scene.LyricSize} />}
      {widget === 'clock' && <ClockOptions options={options} set={onOptions} />}
      {widget === 'pc' && <PcOptions options={options} set={onOptions} />}
      {widget === 'cover' && <CoverOptions options={options} set={onOptions} />}
      {widget === 'details' && <DetailsOptions options={options} set={onOptions} />}
      {widget === 'weather' && <WeatherOptions options={options} set={onOptions} />}
      {widget === 'clock' && <SwitchField checked={item.Tile} label="In a card" onChange={(Tile) => onPlacement({ Tile })} />}

      {widget !== 'lyrics' && !item.Tile && (
        <Group title="Alignment in its box">
          <AlignField choices={horizontalAligns} label="Horizontal" onChange={(AlignX) => onPlacement({ AlignX })} value={item.AlignX || (widget === 'songline' ? 'Start' : 'Center')} />
          <AlignField choices={verticalAligns} label="Vertical" onChange={(AlignY) => onPlacement({ AlignY })} value={item.AlignY || (widget === 'songline' ? 'End' : 'Center')} />
        </Group>
      )}
    </div>
  );
}
