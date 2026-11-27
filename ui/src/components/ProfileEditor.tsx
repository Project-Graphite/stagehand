import { Banner, Button, Checkbox, IconButton, SegmentedControl, Toggle } from '@project-graphite/ui';
import Slider from '@mui/material/Slider';
import { useEffect, useRef, useState } from 'react';
import { host, type DeviceLighting, type EffectInfo, type LightingProfile } from '../bridge.ts';
import { useStore } from '../store.tsx';
import { EffectEditor } from './EffectEditor.tsx';
import { Note, Row, Section } from './Section.tsx';

function Warmth({ value, onChange }: { value: number; onChange: (warmth: number) => void }) {
  const [shown, setShown] = useState<number | null>(null);
  return (
    <div className="flex w-72 items-center gap-3">
      <span className="text-small text-muted">Cooler</span>
      <Slider aria-label="Colour correction" max={100} min={-100} onChange={(_, next) => setShown(next as number)} onChangeCommitted={(_, next) => { setShown(null); onChange(next as number); }} size="small" step={5} value={shown ?? value} />
      <span className="text-small text-muted">Warmer</span>
    </div>
  );
}

function DeviceRow({ device, name, together, effects, first, last, onChange, onMove, onCopyToAll }: {
  device: DeviceLighting;
  name: string;
  together: boolean;
  effects: EffectInfo[];
  first: boolean;
  last: boolean;
  onChange: (device: DeviceLighting) => void;
  onMove: (direction: -1 | 1) => void;
  onCopyToAll: () => void;
}) {
  const [open, setOpen] = useState(false);
  const [adjusting, setAdjusting] = useState(device.Warmth !== 0);
  return (
    <>
      <div className="panel-row flex items-center gap-3">
        <Checkbox checked={device.Included} label={name} onChange={(event) => onChange({ ...device, Included: event.target.checked })} />
        <span className="flex-1" />
        {together && (
          <>
            <IconButton disabled={first} icon="chevron-up" label={`Move ${name} earlier`} onClick={() => onMove(-1)} size="small" />
            <IconButton disabled={last} icon="chevron-down" label={`Move ${name} later`} onClick={() => onMove(1)} size="small" />
          </>
        )}
        <Button disabled={!device.Included} onClick={() => setOpen(!open)} size="small" variant="text">
          {open ? 'Done' : 'Settings'}
        </Button>
      </div>
      {open && device.Included && (
        <div className="border-t border-line bg-paper/40">
          {!together && <EffectEditor effects={effects} onChange={(Effect) => onChange({ ...device, Effect })} value={device.Effect} />}
          {!together && (
            <div className="panel-row flex justify-end">
              <Button onClick={onCopyToAll} size="small" variant="text">
                Use these settings for every device
              </Button>
            </div>
          )}
          <Toggle
            checked={device.Reverse}
            description="Runs the effect the other way through this device."
            label="Flip direction"
            onChange={(Reverse) => onChange({ ...device, Reverse })}
          />
          <Toggle
            checked={adjusting}
            description="Some lights look warmer or cooler than the rest. Correct this device on its own."
            label="Adjust colour"
            onChange={(on) => {
              setAdjusting(on);
              if (!on) onChange({ ...device, Warmth: 0 });
            }}
          />
          {adjusting && (
            <Row label="Colour correction" hint={device.Warmth === 0 ? 'No correction' : `${device.Warmth > 0 ? 'Warmer' : 'Cooler'} by ${Math.abs(device.Warmth)}`}>
              <Warmth onChange={(Warmth) => onChange({ ...device, Warmth })} value={device.Warmth} />
            </Row>
          )}
        </div>
      )}
    </>
  );
}

export function ProfileEditor() {
  const { lighting, setLighting, caseState } = useStore();
  const active = lighting?.profiles.find((profile) => profile.Id === lighting.activeProfile);
  const [draft, setDraft] = useState<LightingProfile | undefined>(active);
  const [error, setError] = useState('');
  const timer = useRef<number | undefined>(undefined);
  const latest = useRef(draft);

  useEffect(() => {
    if (timer.current === undefined) {
      latest.current = active;
      setDraft(active);
    }
  }, [active]);

  useEffect(
    () => () => {
      if (timer.current === undefined || !latest.current) return;
      clearTimeout(timer.current);
      void host.call('lighting.profile.save', { profile: latest.current });
    },
    [],
  );

  if (!lighting || !draft) return null;

  const edit = (next: LightingProfile) => {
    latest.current = next;
    setDraft(next);
    clearTimeout(timer.current);
    timer.current = window.setTimeout(async () => {
      timer.current = undefined;
      try {
        setLighting(await host.call('lighting.profile.save', { profile: next }));
        setError('');
      } catch (failure) {
        setError((failure as Error).message);
      }
    }, 700);
  };
  const setDevice = (index: number, device: DeviceLighting) => edit({ ...draft, Devices: draft.Devices.map((existing, at) => (at === index ? device : existing)) });
  const move = (index: number, direction: -1 | 1) => {
    const devices = [...draft.Devices];
    [devices[index], devices[index + direction]] = [devices[index + direction]!, devices[index]!];
    edit({ ...draft, Devices: devices });
  };
  const names = new Map(lighting.devices.map((device) => [device.id, device.name]));
  const missing = lighting.devices.filter((device) => !draft.Devices.some((existing) => existing.Id === device.id));

  return (
    <>
      {error && <Banner tone="danger">{error}</Banner>}
      {caseState.lightsOff && <Banner tone="info">The lights are off. Changes apply when you turn them back on.</Banner>}
      <Section title="Lighting" description="The same look everywhere, or each device on its own.">
        <div className="panel-row">
          <SegmentedControl
            label="Lighting mode"
            onChange={(mode) => edit({ ...draft, Together: mode === 'together' })}
            options={[
              { value: 'together', label: 'Same for everything' },
              { value: 'each', label: 'Different per device' },
            ]}
            value={draft.Together ? 'together' : 'each'}
          />
        </div>
        {draft.Together ? (
          <EffectEditor effects={lighting.effects} onChange={(All) => edit({ ...draft, All })} value={draft.All} />
        ) : (
          <Note>Open a device below to give it its own effect, colours, speed and brightness. Devices with identical settings share one continuous effect.</Note>
        )}
      </Section>
      <Section title="Devices" description={draft.Together ? 'One effect runs through the devices in this order, like a single strip.' : 'Untick a device to leave it as it is.'}>
        {draft.Devices.map((device, index) => (
          <DeviceRow
            device={device}
            effects={lighting.effects}
            first={index === 0}
            key={device.Id}
            last={index === draft.Devices.length - 1}
            name={names.get(device.Id) ?? 'Unavailable device'}
            onChange={(next) => setDevice(index, next)}
            onCopyToAll={() => edit({ ...draft, Devices: draft.Devices.map((existing) => ({ ...existing, Effect: structuredClone(device.Effect) })) })}
            onMove={(direction) => move(index, direction)}
            together={draft.Together}
          />
        ))}
        {missing.length > 0 && (
          <div className="panel-row flex items-center justify-between gap-3">
            <p className="text-small text-muted">{missing.map((device) => device.name).join(', ')} {missing.length === 1 ? 'is' : 'are'} not in this profile.</p>
            <Button
              onClick={() => edit({ ...draft, Devices: [...draft.Devices, ...missing.map((device) => ({ Id: device.id, Included: true, Reverse: false, Warmth: 0, Effect: structuredClone(draft.All) }))] })}
              size="small"
              variant="secondary"
            >
              Add
            </Button>
          </div>
        )}
      </Section>
    </>
  );
}
