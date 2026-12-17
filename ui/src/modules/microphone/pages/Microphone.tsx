import { Button, ColorSwatches, IconButton, Note, OptionGrid, OptionTile, PageHeader, Row, Section, SegmentedControl, TextField, Toggle } from '../../../shared/components/ui/index.ts';
import { useEffect, useState } from 'react';
import { host, type AudioDevices, type MicLight } from '../../../shared/bridge/bridge.ts';
import { DeviceMissing } from '../../../shared/components/DeviceMissing.tsx';
import { EffectStrip } from '../../../shared/components/EffectStrip.tsx';
import type { PreviewKind } from '../../../shared/utils/lighting.ts';
import { preview, previewColour } from '../../../shared/bridge/livePreview.ts';
import { ShowcaseControls, useShowcase } from '../../../shared/components/EffectShowcase.tsx';
import { fav } from '../../../shared/utils/favourites.ts';
import { Range } from '../../../shared/components/Controls.tsx';
import { signed } from '../../../shared/utils/format.ts';
import { ledColours } from '../../../shared/constants/palettes.ts';
import { useStore } from '../../../shared/store/store.tsx';

function NameToggles({ title, names, chosen, onChange }: { title: string; names: string[]; chosen: string[]; onChange: (chosen: string[]) => void }) {
  return (
    <div>
      <p className="px-4 pt-3 text-small text-muted">{title}</p>
      {[...new Set([...chosen, ...names])].sort().map((name) => (
        <Toggle checked={chosen.includes(name)} key={name} label={name} onChange={(on) => onChange(on ? [...chosen, name] : chosen.filter((candidate) => candidate !== name))} />
      ))}
    </div>
  );
}

const micEffects: { mode: number; name: string; look: PreviewKind }[] = [
  { mode: 1, name: 'Rainbow flow', look: 'rainbow' },
  { mode: 13, name: 'Rainbow wave', look: 'rainbow' },
  { mode: 2, name: 'Colour gradient', look: 'morph' },
  { mode: 3, name: 'Colour breathing', look: 'pulse' },
  { mode: 4, name: 'Colour marquee', look: 'flow' },
];

const micColours = [
  { mode: 5, name: 'Sky blue', colour: '#5AC8FA' },
  { mode: 6, name: 'Yellow', colour: '#FFFF00' },
  { mode: 7, name: 'Green', colour: '#00FF00' },
  { mode: 8, name: 'Cyan', colour: '#00FFFF' },
  { mode: 9, name: 'Red', colour: '#FF0000' },
  { mode: 10, name: 'Blue', colour: '#0000FF' },
  { mode: 11, name: 'Purple', colour: '#8000FF' },
  { mode: 12, name: 'White', colour: '#FFFFFF' },
];

const micPreviewSeconds = 5;

const micModeName = (mode: number) => [...micEffects, ...micColours].find((entry) => entry.mode === mode)?.name ?? `Mode ${mode}`;

function MicEffects() {
  const [mode, setMode] = useState<number | null>(null);
  const [error, setError] = useState('');
  const effects = micEffects.map((effect) => effect.mode);
  const showcase = useShowcase(effects, micPreviewSeconds, (next) => host.call('mic.lightMode.set', { mode: next }), async () => mode !== null && host.call('mic.lightMode.set', { mode }));
  const shown = showcase.playing ?? (mode === 14 || mode === 15 ? 13 : mode);

  useEffect(() => void host.call('mic.lightMode.get').then(setMode, (failure: Error) => setError(failure.message)), []);

  const choose = async (next: number) => {
    await showcase.stop();
    setError('');
    try {
      setMode(await host.call('mic.lightMode.set', { mode: next }));
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  return (
    <>
      {error && (
        <DeviceMissing icon="mic" onRetry={() => host.call('mic.lightMode.get').then((current) => { setMode(current); setError(''); })} title="Microphone not found">
          {error}
        </DeviceMissing>
      )}
      <div className="panel-row grid gap-3">
        <p className="text-body">Effect</p>
        <OptionGrid min="8rem">
          {micEffects.map((effect) => (
            <OptionTile key={effect.mode} label={effect.name} onSelect={() => choose(effect.mode)} selected={effect.mode === shown}>
              <EffectStrip colours={[]} look={effect.look} />
            </OptionTile>
          ))}
        </OptionGrid>
        <p className="text-body">Colour</p>
        <OptionGrid min="6.5rem">
          {micColours.map((colour) => (
            <OptionTile key={colour.mode} label={colour.name} onSelect={() => choose(colour.mode)} selected={colour.mode === shown}>
              <EffectStrip colours={[colour.colour]} look="solid" />
            </OptionTile>
          ))}
        </OptionGrid>
      </div>
      <ShowcaseControls describe={micModeName} items={effects} seconds={micPreviewSeconds} showcase={showcase} />
    </>
  );
}

const micModes: { value: MicLight['Mode']; label: string }[] = [
  { value: 'Off', label: "Mic's own" },
  { value: 'Colour', label: 'Own colour' },
  { value: 'Case', label: 'Follow the case' },
];

function MicLighting() {
  const { settings, update } = useStore();
  const light = settings.MicLight;
  const set = (patch: Partial<MicLight>) => update({ MicLight: { ...light, ...patch } });

  return (
    <Section
      title="Mic lighting"
      description="Mic's own plays an effect saved inside the mic. Own colour and Follow the case are drawn by Stagehand while it runs."
    >
      <Row label="Lighting">
        <SegmentedControl label="Mic lighting" onChange={(Mode) => set({ Mode })} options={micModes} value={light.Mode} />
      </Row>
      {light.Mode === 'Off' && <MicEffects />}
      {light.Mode === 'Colour' && (
        <Row label="Colour">
          <ColorSwatches colors={ledColours} label="Mic colour" onChange={(Colour) => set({ Colour })} onPreview={previewColour((Colour) => ({ MicLight: { ...light, Colour } }))} value={light.Colour} />
        </Row>
      )}
      {light.Mode === 'Case' && (
        <>
          <Toggle checked={light.FollowGlitch} description="Flashes, strobes and tears land on the mic with the case." label="Follow the glitch effect" onChange={(FollowGlitch) => set({ FollowGlitch })} />
          <Toggle checked={light.FollowMusic} description="Pulses to the beat in the music sync colour." label="Follow music sync" onChange={(FollowMusic) => set({ FollowMusic })} />
        </>
      )}
      {light.Mode !== 'Off' && (
        <>
          <Toggle checked={light.OffWithCase} description="Goes dark with the lights shortcut and the sleep timer." label="Turn off with the case lights" onChange={(OffWithCase) => set({ OffWithCase })} />
          <Row label="Brightness">
            <Range format={(value) => `${value}%`} label="Mic brightness" max={100} min={0} onChange={(Brightness) => set({ Brightness })} onPreview={(Brightness) => preview({ MicLight: { ...light, Brightness } })} step={5} value={light.Brightness} />
          </Row>
        </>
      )}
    </Section>
  );
}

export function Microphone() {
  const { settings, update, app, refreshDevices } = useStore();
  const [audio, setAudio] = useState<AudioDevices>({ microphones: [], outputs: [], apps: [] });
  const [appName, setAppName] = useState('');
  useEffect(() => void host.call('audio.get').then(setAudio), []);

  const silence = () => {
    const name = appName.trim().replace(/\.exe$/i, '');
    setAppName('');
    if (name && !settings.SilencedApps.some((silenced) => silenced.toLowerCase() === name.toLowerCase())) update({ SilencedApps: [...settings.SilencedApps, name] });
  };

  return (
    <div className="grid gap-6">
      <PageHeader title="Microphone">Gain, mic lighting, a fixed input level and silenced apps.</PageHeader>
      {!app.hasMic && (
        <DeviceMissing icon="mic" onRetry={refreshDevices} title="Microphone not found">
          Gain and lighting need the FIFINE microphone connected by USB.
        </DeviceMissing>
      )}
      {app.hasMic && (
        <Section title="Mic gain" description="Saved inside the mic, so it applies in every app.">
          <Row favourite={fav.setting('MicGainDb')} label="Gain">
            <Range format={(value) => signed(value, 1, 'dB')} label="Microphone gain" max={12} min={-20} onChange={(MicGainDb) => update({ MicGainDb })} step={0.5} value={settings.MicGainDb ?? app.micGainDb ?? 0} />
          </Row>
        </Section>
      )}
      {app.micLights && <MicLighting />}
      <Section title="Fixed level" description="Call apps such as Zoom, Teams and browsers move the Windows microphone level on their own. Stagehand puts it back within a tenth of a second.">
        <Row label="Level">
          <Range format={(value) => `${value}%`} label="Microphone level" max={100} min={0} onChange={(MicHoldPercent) => update({ MicHoldPercent })} step={1} value={settings.MicHoldPercent} />
        </Row>
        <NameToggles chosen={settings.MicHoldDevices} names={audio.microphones} onChange={(MicHoldDevices) => update({ MicHoldDevices })} title="Microphones to keep at this level" />
      </Section>
      <Section title="Silenced apps" description="These apps stay at 0 volume on the outputs you tick, which keeps them out of your microphone and stream mix.">
        <Row hint="Pick an app that is playing sound, or type its name." label="Add an app">
          <TextField aria-label="App name" className="w-56" list="audio-apps" onChange={(event) => setAppName(event.target.value)} onKeyDown={(event) => event.key === 'Enter' && silence()} placeholder="Discord" size="small" value={appName} />
          <datalist id="audio-apps">
            {audio.apps.map((name) => (
              <option key={name} value={name} />
            ))}
          </datalist>
          <Button icon="plus" onClick={silence} size="small">
            Add
          </Button>
        </Row>
        {settings.SilencedApps.map((name) => (
          <Row key={name} label={name}>
            <IconButton icon="x" label={`Stop silencing ${name}`} onClick={() => update({ SilencedApps: settings.SilencedApps.filter((silenced) => silenced !== name) })} size="small" />
          </Row>
        ))}
        <NameToggles chosen={settings.SilencedOutputs} names={audio.outputs} onChange={(SilencedOutputs) => update({ SilencedOutputs })} title="On these outputs" />
        <Note>An app you remove stays at 0 until you raise it in the Windows volume mixer.</Note>
      </Section>
    </div>
  );
}
