import type { ReactNode } from 'react';
import type { Scene, SceneOptions, SlotAlign } from '../bridge.ts';
import { arrange, compact, designSize, moveWidget, removeWidget, setSlot, widgetIcons, type SceneLayout } from '../scenes.ts';
import { useStore } from '../store.tsx';
import { ChoiceField, Field, percent, pixels, SliderField, SwitchField, times } from './Field.tsx';
import { Button, Icon, SegmentedControl, type IconName } from './ui/index.ts';
import { WeatherSetup } from './WeatherSetup.tsx';

type Patch = (patch: Partial<SceneOptions>) => void;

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
      <SliderField format={times} label="Size" max={2} min={0.5} onChange={(ClockScale) => set({ ClockScale })} step={0.05} value={options.ClockScale} />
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
      <SliderField format={percent} label="Size" max={1.2} min={0.5} onChange={(CoverScale) => set({ CoverScale })} step={0.05} value={options.CoverScale} />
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

const horizontalAligns: { value: Exclude<SlotAlign, ''>; label: string; icon: IconName }[] = [
  { value: 'Start', label: 'Left', icon: 'align-left' },
  { value: 'Center', label: 'Centre', icon: 'align-center' },
  { value: 'End', label: 'Right', icon: 'align-right' },
];

const verticalAligns: typeof horizontalAligns = [
  { value: 'Start', label: 'Top', icon: 'align-top' },
  { value: 'Center', label: 'Middle', icon: 'align-middle' },
  { value: 'End', label: 'Bottom', icon: 'align-bottom' },
];

function AlignField({ label, choices, value, onChange }: { label: string; choices: typeof horizontalAligns; value: Exclude<SlotAlign, ''>; onChange: (value: Exclude<SlotAlign, ''>) => void }) {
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

const lyricSizes: { value: Scene['LyricSize']; label: string }[] = [
  { value: 'Inherit', label: 'Same as other scenes' },
  { value: 'S', label: 'S' },
  { value: 'M', label: 'M' },
  { value: 'L', label: 'L' },
  { value: 'XL', label: 'XL' },
];

const notes: Record<string, string> = {
  lyrics: 'Colours, spacing and animation are under Lyrics look, and apply in every scene.',
  songline: 'Runs along the bottom of the screen with the song and its current line.',
};

export function ModuleInspector({ scene, widget, layout, onOptions, onLayout, onScene }: { scene: Scene; widget: string; layout: SceneLayout; onOptions: Patch; onLayout: (layout: SceneLayout) => void; onScene: (patch: Partial<Scene>) => void }) {
  const { app } = useStore();
  const design = designSize(app.lyricsScreen);
  const shown = compact(layout);
  const index = shown.widgets.indexOf(widget);
  const config = shown.configs[index]!;
  const box = arrange(shown, design.width, design.height)[index];
  const row = shown.widgets.filter((_, position) => !shown.configs[position]!.Line);
  const position = row.indexOf(widget);
  const label = app.widgets.find((candidate) => candidate.id === widget)?.label ?? widget;
  const mode = config.Fixed < 0 ? 'Square' : config.Fixed > 0 ? 'Fixed' : 'Flexible';
  const set = (patch: Parameters<typeof setSlot>[2]) => onLayout(setSlot(shown, widget, patch));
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
        <Button icon="trash" onClick={() => onLayout(removeWidget(shown, widget))} size="small" variant="text">
          Remove
        </Button>
      </div>

      {notes[widget] && <p className="text-small text-muted">{notes[widget]}</p>}
      {widget === 'lyrics' && <ChoiceField hint="Overrides the size from Lyrics look in this scene only." label="Lyrics size" onChange={(LyricSize) => onScene({ LyricSize })} options={lyricSizes} value={scene.LyricSize} />}
      {widget === 'clock' && <ClockOptions options={options} set={onOptions} />}
      {widget === 'pc' && <PcOptions options={options} set={onOptions} />}
      {widget === 'cover' && <CoverOptions options={options} set={onOptions} />}
      {widget === 'details' && <DetailsOptions options={options} set={onOptions} />}
      {widget === 'weather' && <WeatherOptions options={options} set={onOptions} />}
      {widget === 'clock' && <SwitchField checked={config.Tile} label="In a card" onChange={(Tile) => set({ Tile })} />}

      {widget !== 'lyrics' && !config.Tile && (
        <Group title="Alignment">
          <AlignField choices={horizontalAligns} label="Horizontal" onChange={(AlignX) => set({ AlignX })} value={config.AlignX || (widget === 'songline' ? 'Start' : 'Center')} />
          {widget !== 'songline' && <AlignField choices={verticalAligns} label="Vertical" onChange={(AlignY) => set({ AlignY })} value={config.AlignY || 'Center'} />}
        </Group>
      )}

      {!config.Line && (
        <Group title="Position">
          <ChoiceField
            label="Width"
            onChange={(next) => set(next === 'Flexible' ? { Fixed: 0, Weight: config.Weight || 1 } : next === 'Square' ? { Fixed: -1 } : { Fixed: Math.max(100, Math.round(box?.width ?? 400)) })}
            options={[{ value: 'Flexible', label: 'Flexible' }, { value: 'Fixed', label: 'Fixed' }, ...(widget === 'cover' ? [{ value: 'Square', label: 'Square' }] : [])]}
            value={mode}
          />
          {mode === 'Flexible' && <SliderField format={times} hint="Against the other flexible modules" label="Share" max={4} min={0.5} onChange={(Weight) => set({ Weight })} step={0.1} value={config.Weight} />}
          {mode === 'Fixed' && <SliderField format={pixels} label="Fixed width" max={900} min={100} onChange={(Fixed) => set({ Fixed })} step={10} value={config.Fixed} />}
          {position > 0 && <SliderField format={pixels} label="Space before" max={200} min={0} onChange={(Gap) => set({ Gap })} step={4} value={config.Gap} />}
          {(position === 0 || position === row.length - 1) && <SliderField format={pixels} label={position === 0 ? 'Left padding' : 'Right padding'} max={300} min={0} onChange={(Edge) => set({ Edge })} step={4} value={config.Edge} />}
          {row.length > 1 && (
            <div className="flex gap-2 pt-2">
              <Button disabled={position === 0} icon="chevron-left" onClick={() => onLayout(moveWidget(shown, widget, position - 1))} size="small" variant="secondary">
                Move left
              </Button>
              <Button disabled={position === row.length - 1} icon="chevron-right" onClick={() => onLayout(moveWidget(shown, widget, position + 1))} size="small" variant="secondary">
                Move right
              </Button>
            </div>
          )}
        </Group>
      )}
    </div>
  );
}
