import { Banner, Button, Note, SectionHeading, SegmentedControl, Slider, SortableList, Switch, Toggle } from './ui/index.ts';
import './lighting.css';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { host, type DeviceLighting, type EffectInfo, type LightingProfile } from '../bridge.ts';
import { colourless, correctedColour, deviceEffect, hasGains, stripColours } from '../lighting.ts';
import { useStore } from '../store.tsx';
import { Range } from './Controls.tsx';
import { EffectEditor } from './EffectEditor.tsx';
import { EffectStrip } from './EffectStrip.tsx';
import { MirrorStatus } from './LightingLink.tsx';

const gainChannels = [
  { key: 'Red', letter: 'R' },
  { key: 'Green', letter: 'G' },
  { key: 'Blue', letter: 'B' },
] as const;

function Warmth({ value, onChange }: { value: number; onChange: (warmth: number) => void }) {
  const [shown, setShown] = useState<number | null>(null);
  return (
    <div className="flex w-72 items-center gap-3">
      <span className="text-small text-muted">Cooler</span>
      <Slider
        label="Colour correction"
        max={100}
        min={-100}
        onChange={setShown}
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

function Corrected({ colours, device }: { colours: string[]; device: DeviceLighting }) {
  return (
    <div aria-label="Colours before and after the adjustment" className="flex flex-wrap items-center gap-4" role="img">
      {colours.map((colour, index) => (
        <span className="flex items-center gap-1.5" key={index}>
          <span className="size-6 rounded-mark outline outline-1 outline-line" style={{ background: colour }} />
          <span className="text-small text-faint">to</span>
          <span className="size-6 rounded-mark outline outline-1 outline-line" style={{ background: correctedColour(colour, device) }} />
        </span>
      ))}
    </div>
  );
}

function Adjustment({ device, profile, effects, onChange }: { device: DeviceLighting; profile: LightingProfile; effects: EffectInfo[]; onChange: (device: DeviceLighting) => void }) {
  const setting = deviceEffect(profile, device);
  const own = colourless(effects.find((info) => info.Id === setting.Effect));
  const adjusted = hasGains(device) || device.Warmth !== 0;
  return (
    <div className="grid gap-4 px-4 py-4">
      <div className="flex items-center justify-between gap-3">
        <p className="text-body">Colour adjustment</p>
        <Button disabled={!adjusted} onClick={() => onChange({ ...device, Warmth: 0, Red: 100, Green: 100, Blue: 100 })} size="small" variant="text">
          Reset
        </Button>
      </div>
      <div className="flex items-center justify-between gap-6">
        <div>
          <p className="text-body">Warm or cool</p>
          <p className="text-small text-muted">{device.Warmth === 0 ? 'No correction' : `${device.Warmth > 0 ? 'Warmer' : 'Cooler'} by ${Math.abs(device.Warmth)}`}</p>
        </div>
        <Warmth onChange={(Warmth) => onChange({ ...device, Warmth })} value={device.Warmth} />
      </div>
      <div className="grid gap-2.5">
        <p className="text-small text-muted">Red, green and blue strength for this device, from 0 to 200 percent. Use it when a light looks tinted.</p>
        {gainChannels.map(({ key, letter }) => (
          <div className="flex items-center justify-between gap-6" key={key}>
            <span aria-hidden="true" className="w-4 font-mono text-small text-muted">
              {letter}
            </span>
            <Range format={(value) => `${value}%`} label={`${key} strength`} max={200} min={0} onChange={(value) => onChange({ ...device, [key]: value })} step={5} value={device[key]} />
          </div>
        ))}
        {own ? (
          <p className="text-small text-muted">This effect makes its own colours, so red, green and blue strength can't change it. Warm or cool still applies.</p>
        ) : (
          <Corrected colours={setting.Colors} device={device} />
        )}
        {profile.Together && hasGains(device) && !own && <p className="text-small text-muted">An adjusted device runs its own copy of the effect, so a flowing effect doesn't carry through it.</p>}
      </div>
    </div>
  );
}

function DeviceCard({ device, name, index, grip, profile, effects, onChange, onCopyToAll }: {
  device: DeviceLighting;
  name: string;
  index: number;
  grip: ReactNode;
  profile: LightingProfile;
  effects: EffectInfo[];
  onChange: (device: DeviceLighting) => void;
  onCopyToAll: () => void;
}) {
  const [open, setOpen] = useState(false);
  const setting = deviceEffect(profile, device);
  const info = effects.find((effect) => effect.Id === setting.Effect);
  const summary = [info?.Name, device.Reverse && 'flipped', hasGains(device) && 'colour adjusted', device.Warmth !== 0 && (device.Warmth > 0 ? 'warmer' : 'cooler')].filter(Boolean).join(' · ');
  return (
    <div className="device-card" data-off={!device.Included}>
      <div className="flex items-center gap-3 px-3 py-2.5">
        {grip}
        {profile.Together && <span className="w-4 text-center font-mono text-small text-faint">{index + 1}</span>}
        <div className="device-info min-w-0 flex-1">
          <p className="truncate text-body">{name}</p>
          <p className="truncate text-small text-muted">{device.Included ? summary : 'Left as it is'}</p>
        </div>
        {device.Included && (
          <div className="device-info w-36 shrink-0">
            <EffectStrip colours={stripColours(setting, device)} effect={setting.Effect} />
          </div>
        )}
        <Switch checked={device.Included} label={`Control ${name}`} onChange={(Included) => onChange({ ...device, Included })} />
        <Button aria-expanded={open} disabled={!device.Included} onClick={() => setOpen(!open)} size="small" variant="text">
          {open ? 'Done' : 'Edit'}
        </Button>
      </div>
      {open && device.Included && (
        <div className="border-t border-line-soft">
          {!profile.Together && (
            <>
              <EffectEditor effects={effects} onChange={(Effect) => onChange({ ...device, Effect })} value={device.Effect} />
              <div className="panel-row flex justify-end">
                <Button onClick={onCopyToAll} size="small" variant="text">
                  Use these settings for every device
                </Button>
              </div>
            </>
          )}
          <Toggle checked={device.Reverse} description="Runs the effect the other way through this device." label="Flip direction" onChange={(Reverse) => onChange({ ...device, Reverse })} />
          <div className="border-t border-line-soft">
            <Adjustment device={device} effects={effects} onChange={onChange} profile={profile} />
          </div>
        </div>
      )}
    </div>
  );
}

export function ProfileEditor() {
  const { lighting, setLighting, caseState, setCaseState } = useStore();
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
  const setDevice = (id: string, device: DeviceLighting) => edit({ ...draft, Devices: draft.Devices.map((existing) => (existing.Id === id ? device : existing)) });
  const names = new Map(lighting.devices.map((device) => [device.id, device.name]));
  const missing = lighting.devices.filter((device) => !draft.Devices.some((existing) => existing.Id === device.id));

  return (
    <div className="grid gap-8">
      {error && <Banner tone="danger">{error}</Banner>}
      {caseState.lightsOff && (
        <Banner
          action={
            <Button onClick={async () => setCaseState(await host.call('case.setLights', { on: true }))} size="small" variant="secondary">
              Turn lights on
            </Button>
          }
          tone="info"
        >
          The lights are off. Changes apply when you turn them back on.
        </Banner>
      )}
      <section className="grid gap-2.5">
        <SectionHeading description="The same look everywhere, or each device on its own." title={`Look: ${draft.Name}`} />
        <div className="panel-rows">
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
            <>
              <EffectEditor effects={lighting.effects} onChange={(All) => edit({ ...draft, All })} value={draft.All} />
              {draft.All.Effect === 1000 && <MirrorStatus effect="glitch" />}
            </>
          ) : (
            <Note>Open a device below to give it its own effect, colours, speed and brightness. Devices with identical settings share one continuous effect.</Note>
          )}
        </div>
      </section>
      <section className="grid gap-2.5">
        <SectionHeading
          description={draft.Together ? 'Drag to set the order. One effect runs through the devices in this order, like a single strip.' : 'Drag to reorder. Switch a device off to leave it as it is.'}
          title="Devices"
        />
        <SortableList
          getKey={(device) => device.Id}
          items={draft.Devices}
          label="Devices in this profile"
          onReorder={(Devices) => edit({ ...draft, Devices })}
          renderItem={(device, { index, grip }) => (
            <DeviceCard
              device={device}
              effects={lighting.effects}
              grip={grip}
              index={index}
              name={names.get(device.Id) ?? 'Unavailable device'}
              onChange={(next) => setDevice(device.Id, next)}
              onCopyToAll={() => edit({ ...draft, Devices: draft.Devices.map((existing) => ({ ...existing, Effect: structuredClone(device.Effect) })) })}
              profile={draft}
            />
          )}
        />
        {missing.length > 0 && (
          <div className="panel flex items-center justify-between gap-3 px-4 py-3">
            <p className="text-small text-muted">
              {missing.map((device) => device.name).join(', ')} {missing.length === 1 ? 'is' : 'are'} not in this profile.
            </p>
            <Button
              onClick={() => edit({ ...draft, Devices: [...draft.Devices, ...missing.map((device) => ({ Id: device.id, Included: true, Reverse: false, Warmth: 0, Red: 100, Green: 100, Blue: 100, Effect: structuredClone(draft.All) }))] })}
              size="small"
              variant="secondary"
            >
              Add
            </Button>
          </div>
        )}
      </section>
    </div>
  );
}
