import { ColorSwatches, Note, OptionGrid, OptionTile, SegmentedControl } from '../../../shared/components/ui/index.ts';
import { useState } from 'react';
import type { EffectInfo, EffectSetting } from '../../../shared/bridge/bridge.ts';
import { Range } from '../../../shared/components/Controls.tsx';
import { EffectStrip } from '../../../shared/components/EffectStrip.tsx';
import { ledColours } from '../../../shared/constants/palettes.ts';

const speedNames = ['Slowest', 'Slow', 'Medium', 'Fast', 'Fastest'];
const amountNames = ['Subtle', 'Light', 'Medium', 'Heavy', 'Chaos'];
const glitchColourNames = ['Base light', 'Accent', 'Flash'];

function withEffect(effects: EffectInfo[], current: EffectSetting, id: number): EffectSetting {
  const info = effects.find((effect) => effect.Id === id)!;
  return { ...current, Effect: id, Colors: info.Colors.map((fallback, index) => current.Colors[index] ?? fallback) };
}

function Colours({ value, names, onChange }: { value: EffectSetting; names?: string[]; onChange: (value: EffectSetting) => void }) {
  const [picked, setPicked] = useState(0);
  const slot = Math.min(picked, value.Colors.length - 1);
  const set = (colour: string) => onChange({ ...value, Colors: value.Colors.map((existing, at) => (at === slot ? colour : existing)) });
  return (
    <div className="panel-row flex flex-wrap items-center gap-x-6 gap-y-3">
      <p className="basis-24 text-body">{value.Colors.length > 1 ? 'Colours' : 'Colour'}</p>
      {value.Colors.length > 1 && (
        <div aria-label="Colour to edit" className="flex gap-2" role="group">
          {value.Colors.map((colour, index) => (
            <button aria-label={names?.[index] ?? `Colour ${index + 1}`} aria-pressed={index === slot} className="chip-colour" key={index} onClick={() => setPicked(index)} style={{ background: colour }} type="button" />
          ))}
        </div>
      )}
      {names && <p className="w-24 text-small text-muted">{names[slot]}</p>}
      <ColorSwatches colors={ledColours} label={names?.[slot] ?? `Colour ${slot + 1}`} onChange={set} value={value.Colors[slot]!} />
    </div>
  );
}

export function EffectEditor({ effects, value, onChange }: { effects: EffectInfo[]; value: EffectSetting; onChange: (value: EffectSetting) => void }) {
  const info = effects.find((effect) => effect.Id === value.Effect) ?? effects[0]!;
  return (
    <>
      <div className="panel-row grid gap-2.5">
        <p className="text-body">Effect</p>
        <OptionGrid min="8rem">
          {effects.map((effect) => (
            <OptionTile key={effect.Id} label={effect.Name} onSelect={() => onChange(withEffect(effects, value, effect.Id))} selected={effect.Id === value.Effect}>
              <EffectStrip colours={effect.Id === value.Effect ? value.Colors : effect.Colors} effect={effect.Id} />
            </OptionTile>
          ))}
        </OptionGrid>
      </div>
      {info.Colors.length > 0 && <Colours names={info.Software ? glitchColourNames : undefined} onChange={onChange} value={value} />}
      {info.Speed && (
        <div className="panel-row flex items-center justify-between gap-6">
          <p className="text-body">Speed</p>
          <Range format={(step) => speedNames[step - 1]!} label="Speed" max={5} min={1} onChange={(Speed) => onChange({ ...value, Speed })} step={1} value={value.Speed} />
        </div>
      )}
      {info.Amount && (
        <div className="panel-row flex items-center justify-between gap-6">
          <p className="text-body">Glitch amount</p>
          <Range format={(step) => amountNames[step - 1]!} label="Glitch amount" max={5} min={1} onChange={(Amount) => onChange({ ...value, Amount })} step={1} value={value.Amount} />
        </div>
      )}
      <div className="panel-row flex items-center justify-between gap-6">
        <p className="text-body">Brightness</p>
        <Range format={(step) => `${(step - 1) * 25}%`} label="Brightness" max={5} min={1} onChange={(Brightness) => onChange({ ...value, Brightness })} step={1} value={value.Brightness} />
      </div>
      {info.Direction && (
        <div className="panel-row flex items-center justify-between gap-6">
          <p className="text-body">Direction</p>
          <SegmentedControl
            label="Direction"
            onChange={(direction) => onChange({ ...value, Direction: Number(direction) })}
            options={[
              { value: '0', label: 'Forward' },
              { value: '1', label: 'Reverse' },
            ]}
            value={String(value.Direction)}
          />
        </div>
      )}
      {info.Software && <Note>Drawn by Stagehand while it runs, so it can layer meteors, echoes, ripples and glitches. Fans and the cooler cycle their own Echo, Meteor, Warning and Ripple effects in these colours.</Note>}
    </>
  );
}
