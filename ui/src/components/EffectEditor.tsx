import { SegmentedControl, Select } from '@project-graphite/ui';
import type { EffectInfo, EffectSetting } from '../bridge.ts';
import { Range } from './Controls.tsx';
import { Row } from './Section.tsx';

const speedNames = ['Slowest', 'Slow', 'Medium', 'Fast', 'Fastest'];

export function withEffect(effects: EffectInfo[], current: EffectSetting, id: number): EffectSetting {
  const info = effects.find((effect) => effect.Id === id)!;
  return { ...current, Effect: id, Colors: info.Colors.map((fallback, index) => current.Colors[index] ?? fallback) };
}

export function EffectEditor({ effects, value, onChange }: { effects: EffectInfo[]; value: EffectSetting; onChange: (value: EffectSetting) => void }) {
  const info = effects.find((effect) => effect.Id === value.Effect) ?? effects[0]!;
  return (
    <>
      <Row label="Effect">
        <Select size="small"
          aria-label="Effect"
          onChange={(id) => onChange(withEffect(effects, value, Number(id)))}
          options={effects.map((effect) => ({ value: String(effect.Id), label: effect.Name }))}
          value={String(value.Effect)}
        />
      </Row>
      {info.Colors.length > 0 && (
        <Row label={info.Colors.length > 1 ? 'Colours' : 'Colour'}>
          <div className="flex gap-2.5">
            {value.Colors.map((colour, index) => (
              <input
                aria-label={`Colour ${index + 1}`}
                className="colour-input"
                key={index}
                onChange={(event) => onChange({ ...value, Colors: value.Colors.map((existing, at) => (at === index ? event.target.value.toUpperCase() : existing)) })}
                type="color"
                value={colour.toLowerCase()}
              />
            ))}
          </div>
        </Row>
      )}
      {info.Speed && (
        <Row label="Speed">
          <Range format={(step) => speedNames[step - 1]!} label="Speed" max={5} min={1} onChange={(Speed) => onChange({ ...value, Speed })} step={1} value={value.Speed} />
        </Row>
      )}
      <Row label="Brightness">
        <Range format={(step) => `${(step - 1) * 25}%`} label="Brightness" max={5} min={1} onChange={(Brightness) => onChange({ ...value, Brightness })} step={1} value={value.Brightness} />
      </Row>
      {info.Direction && (
        <Row label="Direction">
          <SegmentedControl
            label="Direction"
            onChange={(direction) => onChange({ ...value, Direction: Number(direction) })}
            options={[
              { value: '0', label: 'Forward' },
              { value: '1', label: 'Reverse' },
            ]}
            value={String(value.Direction)}
          />
        </Row>
      )}
    </>
  );
}
