import { useEffect, useState, type ReactNode } from 'react';
import { host, type Scene, type SceneOptions, type WidgetAlign, type WidgetPlacement } from '../../../shared/bridge/bridge.ts';
import { baseHeight, baseWidth, widgetIcons } from '../../../shared/utils/scenes.ts';
import { useStore } from '../../../shared/store/store.tsx';
import { ChoiceField, Field, percent, pixels, SliderField, SwitchField } from './Field.tsx';
import { Button, Icon, IconButton, Note, SegmentedControl, type IconName } from '../../../shared/components/ui/index.ts';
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

function ClockOptions({ options, set, tile, onTile }: { options: SceneOptions; set: Patch; tile: boolean; onTile: (tile: boolean) => void }) {
  return (
    <>
      <ChoiceField label="Hours" onChange={(value) => set({ ClockHour24: value === '24' })} options={[{ value: '24', label: '24 h' }, { value: '12', label: '12 h' }]} value={options.ClockHour24 ? '24' : '12'} />
      <SwitchField checked={options.ClockSeconds} label="Seconds" onChange={(ClockSeconds) => set({ ClockSeconds })} />
      <SwitchField checked={options.ClockDate} label="Date" onChange={(ClockDate) => set({ ClockDate })} />
      {options.ClockDate && <ChoiceField label="Date format" onChange={(ClockDateStyle) => set({ ClockDateStyle })} options={[{ value: 'Full', label: 'Saturday 28 November' }, { value: 'Short', label: 'Sat 28 Nov' }, { value: 'Numeric', label: 'Numbers' }]} value={options.ClockDateStyle} />}
      <ChoiceField label="Weight" onChange={(ClockWeight) => set({ ClockWeight })} options={[{ value: 'Light', label: 'Light' }, { value: 'Regular', label: 'Regular' }, { value: 'Bold', label: 'Bold' }]} value={options.ClockWeight} />
      <SwitchField checked={tile} label="In a card" onChange={onTile} />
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
      {options.PcStyle !== 'Compact' && <SwitchField checked={options.PcHistory} hint="The last minute as a graph instead of a bar" label="History graph" onChange={(PcHistory) => set({ PcHistory })} />}
    </>
  );
}

function NetworkOptions({ options, set }: { options: SceneOptions; set: Patch }) {
  return (
    <>
      <SwitchField checked={options.NetworkDown} label="Download" onChange={(NetworkDown) => set({ NetworkDown })} />
      <SwitchField checked={options.NetworkUp} label="Upload" onChange={(NetworkUp) => set({ NetworkUp })} />
      <SwitchField checked={options.NetworkPing} hint="To 1.1.1.1 every 5 seconds, with packet loss over the last minute" label="Ping" onChange={(NetworkPing) => set({ NetworkPing })} />
      <SwitchField checked={options.NetworkHistory} hint="The last minute as a graph" label="History graph" onChange={(NetworkHistory) => set({ NetworkHistory })} />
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
      <SwitchField checked={options.WeatherHourly} hint="The next four hours" label="Hourly" onChange={(WeatherHourly) => set({ WeatherHourly })} />
      <div className="pt-3">
        <WeatherSetup />
      </div>
    </>
  );
}

function AgentsOptions({ options, set }: { options: SceneOptions; set: Patch }) {
  return (
    <>
      <SwitchField checked={options.AgentsClaude} label="Claude Code" onChange={(AgentsClaude) => set({ AgentsClaude })} />
      <SwitchField checked={options.AgentsCodex} label="Codex" onChange={(AgentsCodex) => set({ AgentsCodex })} />
    </>
  );
}

function FpsOptions({ options, set }: { options: SceneOptions; set: Patch }) {
  const { app } = useStore();
  const [asked, setAsked] = useState<boolean | null>(null);
  return (
    <>
      <SwitchField checked={options.FpsLows} hint="From the slowest frames of the last 30 seconds" label="1% and 0.1% lows" onChange={(FpsLows) => set({ FpsLows })} />
      <SwitchField checked={options.FpsFrameTime} label="Frame time" onChange={(FpsFrameTime) => set({ FpsFrameTime })} />
      <SwitchField checked={options.FpsHistory} hint="The last minute as a graph" label="History graph" onChange={(FpsHistory) => set({ FpsHistory })} />
      {!app.fpsAllowed && (
        <div className="grid gap-2 pt-3">
          <Note>{asked ? 'Allowed. Sign out of Windows and back in, and FPS starts.' : 'Measuring frames needs one-time permission: Windows adds you to the Performance Log Users group. It asks for an administrator first.'}</Note>
          {!asked && (
            <Button onClick={async () => setAsked(await host.call('fps.allow'))} size="small" variant="secondary">
              Allow FPS measuring
            </Button>
          )}
          {asked === false && <p className="text-small text-muted">Windows didn't add you. Try again, and choose Yes when it asks.</p>}
        </div>
      )}
    </>
  );
}

function DrivesOptions({ options, set }: { options: SceneOptions; set: Patch }) {
  return <SwitchField checked={options.DrivesSpeed} hint="Read and write across all drives, as graphs" label="Speed" onChange={(DrivesSpeed) => set({ DrivesSpeed })} />;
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

function NumberField({ label, name, value, min, max, onChange }: { label: string; name: string; value: number; min: number; max: number; onChange: (value: number) => void }) {
  const [draft, setDraft] = useState(String(Math.round(value)));
  useEffect(() => setDraft(String(Math.round(value))), [value]);
  const commit = () => {
    const next = Math.min(max, Math.max(min, Math.round(Number(draft))));
    if (Number.isFinite(next) && next !== Math.round(value)) onChange(next);
    else setDraft(String(Math.round(value)));
  };
  return (
    <label className="field flex items-center gap-2" data-size="small" title={name}>
      <span className="mono-sm text-faint">{label}</span>
      <input aria-label={name} className="w-full min-w-0 bg-transparent font-mono text-small text-ink outline-none" inputMode="numeric" max={max} min={min} onBlur={commit} onChange={(event) => setDraft(event.target.value)} onKeyDown={(event) => event.key === 'Enter' && event.currentTarget.blur()} type="number" value={draft} />
    </label>
  );
}

const lyricSizes: { value: Scene['LyricSize']; label: string }[] = [
  { value: 'Inherit', label: 'Default' },
  { value: 'S', label: 'S' },
  { value: 'M', label: 'M' },
  { value: 'L', label: 'L' },
  { value: 'XL', label: 'XL' },
];

const notes: Record<string, string> = {
  lyrics: 'Colours, spacing and animation are under Lyrics look, and apply in every scene.',
  songline: 'Shows the song and its current line in one row.',
  fps: 'Frames of the app in front, from DirectX 9 to 12. Vulkan and OpenGL games count only when they present through DirectX.',
  drives: 'How full each fixed drive is, up to four. A drive over 90% full turns red.',
  agents: 'Your three most recent sessions from the last half hour, and whether each is working or waiting for you.',
};

export function ModuleInspector({ scene, item, onPlacement, onRemove, onOptions, onScene }: { scene: Scene; item: WidgetPlacement; onPlacement: (patch: Partial<WidgetPlacement>) => void; onRemove: () => void; onOptions: Patch; onScene: (patch: Partial<Scene>) => void }) {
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

      {widget === 'lyrics' && <ChoiceField hint="Overrides the size from Lyrics look in this scene only." label="Lyrics size" onChange={(LyricSize) => onScene({ LyricSize })} options={lyricSizes} value={scene.LyricSize} />}
      {widget === 'clock' && <ClockOptions onTile={(Tile) => onPlacement({ Tile })} options={options} set={onOptions} tile={item.Tile} />}
      {widget === 'pc' && <PcOptions options={options} set={onOptions} />}
      {widget === 'network' && <NetworkOptions options={options} set={onOptions} />}
      {widget === 'cover' && <CoverOptions options={options} set={onOptions} />}
      {widget === 'details' && <DetailsOptions options={options} set={onOptions} />}
      {widget === 'weather' && <WeatherOptions options={options} set={onOptions} />}
      {widget === 'agents' && <AgentsOptions options={options} set={onOptions} />}
      {widget === 'fps' && <FpsOptions options={options} set={onOptions} />}
      {widget === 'drives' && <DrivesOptions options={options} set={onOptions} />}

      <Group title="Size and position">
        <div className="grid grid-cols-2 gap-2 pb-2">
          <NumberField label="X" max={baseWidth - item.Width} min={0} name="Left" onChange={(X) => onPlacement({ X })} value={item.X} />
          <NumberField label="Y" max={baseHeight - item.Height} min={0} name="Top" onChange={(Y) => onPlacement({ Y })} value={item.Y} />
          <NumberField label="W" max={baseWidth - item.X} min={40} name="Width" onChange={(Width) => onPlacement({ Width })} value={item.Width} />
          <NumberField label="H" max={baseHeight - item.Y} min={40} name="Height" onChange={(Height) => onPlacement({ Height })} value={item.Height} />
        </div>
        <Field label="On the screen">
          <div className="flex gap-1">
            <IconButton icon="align-center" label="Centre across the screen" onClick={() => onPlacement({ X: Math.round((baseWidth - item.Width) / 2) })} size="small" />
            <IconButton icon="align-middle" label="Centre down the screen" onClick={() => onPlacement({ Y: Math.round((baseHeight - item.Height) / 2) })} size="small" />
            <IconButton icon="fill-width" label="Fill the screen's width" onClick={() => onPlacement({ X: 0, Width: baseWidth })} size="small" />
          </div>
        </Field>
        <SliderField format={percent} hint="Never grows past its box: make the box bigger for more." label="Scale" max={3} min={0.25} onChange={(Scale) => onPlacement({ Scale })} reset={1} step={0.05} value={item.Scale} />
      </Group>

      {widget !== 'lyrics' && !item.Tile && (
        <Group title="Alignment in its box">
          <AlignField choices={horizontalAligns} label="Horizontal" onChange={(AlignX) => onPlacement({ AlignX })} value={item.AlignX || (widget === 'songline' ? 'Start' : 'Center')} />
          <AlignField choices={verticalAligns} label="Vertical" onChange={(AlignY) => onPlacement({ AlignY })} value={item.AlignY || (widget === 'songline' ? 'End' : 'Center')} />
        </Group>
      )}
    </div>
  );
}
