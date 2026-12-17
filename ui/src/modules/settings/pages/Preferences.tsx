import { Button, ColorSwatches, IconButton, Note, OptionGrid, OptionTile, PageHeader, Row, Section, SegmentedControl, Select, TabPanel, Tabs, TextField, Toggle } from '../../../shared/components/ui/index.ts';
import { lazy, Suspense, useEffect, useState } from 'react';
import { host, type AudioDevices, type MicLight } from '../../../shared/bridge/bridge.ts';
import { BackupSection } from '../components/Backup.tsx';
import { DeviceMissing } from '../../../shared/components/DeviceMissing.tsx';
import { DiagnosticsPanel } from '../components/DiagnosticsPanel.tsx';
import { SettingsSearch } from '../components/SettingsSearch.tsx';
import { EffectStrip } from '../../../shared/components/EffectStrip.tsx';
import type { PreviewKind } from '../../../shared/utils/lighting.ts';
import { preview, previewColour } from '../../../shared/bridge/livePreview.ts';
import { ShowcaseControls, useShowcase } from '../../../shared/components/EffectShowcase.tsx';
import { fav } from '../../../shared/utils/favourites.ts';
import { HotkeyField, Range } from '../../../shared/components/Controls.tsx';
import { signed } from '../../../shared/utils/format.ts';
import { ledColours } from '../../../shared/constants/palettes.ts';
import { UpdateRow } from '../../update/index.ts';
import { useLive, useStore } from '../../../shared/store/store.tsx';

const KeyboardSettings = lazy(() => import('../../keyboard/index.ts').then((module) => ({ default: module.KeyboardSettings })));
const WhiteCorrection = lazy(() => import('./WhiteCorrection.tsx').then((module) => ({ default: module.WhiteCorrection })));

const howItWorks = [
  ['Now playing', 'Windows media controls report the song, cover and position from any player, from Spotify to a browser tab.'],
  ['Lyrics', 'Lyrics show for Spotify only. The Spicetify extension hands over the word-by-word lyrics Spicy Lyrics has already loaded, or Spotify\'s own lines. Everything else shows its picture and title.'],
  ['PC stats', 'CPU and RAM readings come from Windows, GPU readings from the NVIDIA driver.'],
  ['Case', 'Lights and screens switch through L-Connect 3 on this PC, so it must be running.'],
  ['Privacy', 'Stagehand sends nothing about what you play. Lyrics reach it from Spotify on this PC.'],
];

type TabId = 'general' | 'shortcuts' | 'microphone' | 'keyboard' | 'white' | 'advanced' | 'diagnostics' | 'about';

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
function SpicetifyRepair() {
  const [repairing, setRepairing] = useState(false);
  const [result, setResult] = useState('');

  const repair = async () => {
    setRepairing(true);
    setResult('');
    try {
      const state = await host.call('spicetify.repair');
      setResult(state.ok ? `Done. ${state.detail}.` : `Still not working: ${state.detail}.`);
    } catch (failure) {
      setResult(`Repair failed: ${(failure as Error).message}`);
    } finally {
      setRepairing(false);
    }
  };

  return (
    <Row hint={repairing ? 'Patching Spotify. It restarts once; this can take a minute.' : result || 'Reinstalls what is missing and patches Spotify again from a fresh backup right away, even while music plays.'} label="Repair Spotify now">
      <Button disabled={repairing} icon="repeat" onClick={() => void repair()} size="small">
        {repairing ? 'Repairing' : 'Repair now'}
      </Button>
    </Row>
  );
}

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

function Microphone() {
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
    <>
      {!app.hasMic && (
        <DeviceMissing icon="mic" onRetry={refreshDevices} title="Microphone not found">
          Gain and lighting need the FIFINE microphone connected by USB.
        </DeviceMissing>
      )}
      {app.hasMic && (
        <Section title="Microphone" description="Saved inside the mic, so it applies in every app.">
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
    </>
  );
}

export function Preferences() {
  const { settings, update, app, setApp } = useStore();
  const { caseState } = useLive();
  const [tab, setTab] = useState<TabId>(() => (new URLSearchParams(location.hash.split('?')[1] ?? '').get('tab') ?? 'general') as TabId);
  const tabs: { value: TabId; label: string }[] = [
    { value: 'general', label: 'General' },
    ...(caseState.available ? [{ value: 'shortcuts' as const, label: 'Shortcuts' }] : []),
    { value: 'microphone', label: 'Microphone' },
    ...(app.keyboard ? [{ value: 'keyboard' as const, label: 'Keyboard' }] : []),
    ...(caseState.available || app.keyboard || app.micLights ? [{ value: 'white' as const, label: 'White correction' }] : []),
    { value: 'advanced', label: 'Advanced' },
    { value: 'diagnostics', label: 'Diagnostics' },
    { value: 'about', label: 'About' },
  ];
  const shown = tabs.some((candidate) => candidate.value === tab) ? tab : 'general';
  const choose = (next: TabId) => {
    setTab(next);
    history.replaceState(null, '', `#/settings?tab=${next}`);
  };

  return (
    <div className="grid gap-6">
      <PageHeader actions={<SettingsSearch onJump={choose} tabs={tabs} />} title="Settings" />
      <Tabs
        id="settings"
        label="Settings"
        onChange={choose}
        tabs={tabs}
        value={shown}
      />
      <TabPanel id="settings" value={shown}>

        {shown === 'general' && (
          <>
            <Section title="Startup">
              <Toggle checked={app.startWithWindows} label="Start with Windows" onChange={async (enabled) => setApp({ startWithWindows: await host.call('startup.set', { enabled }) })} />
              <Toggle checked={settings.ShowTrayIcon} favourite={fav.setting('ShowTrayIcon')} description="Without it, open Stagehand from the Start menu." label="Tray icon" onChange={(ShowTrayIcon) => update({ ShowTrayIcon })} />
            </Section>
            <Section title="Lyrics screen" description="How you can reach the screen that shows the lyrics.">
              <Toggle
                checked={settings.KeepMouseOff}
                favourite={fav.setting('KeepMouseOff')}
                description="Turn it off to hover the lyrics screen for playback controls and click a lyric to jump to it."
                label="Keep the mouse off the lyrics screen"
                onChange={(KeepMouseOff) => update({ KeepMouseOff })}
              />
              {!settings.KeepMouseOff && <Toggle checked={settings.HoverControls} favourite={fav.setting('HoverControls')} description="Previous, play and next appear when the pointer is over the screen." label="Playback controls on hover" onChange={(HoverControls) => update({ HoverControls })} />}
            </Section>
            <div className="panel flex items-center justify-between gap-4 p-4">
              <div>
                <p className="text-body">Stop Stagehand</p>
                <p className="text-small text-muted">Closes the lyrics screen and the background agent until you open Stagehand again.</p>
              </div>
              <Button icon="power" variant="danger" onClick={() => host.call('app.stop')}>
                Stop
              </Button>
            </div>
          </>
        )}

        {shown === 'shortcuts' && (
          <Section title="Shortcuts" description="Click one, then press the keys with Ctrl, Alt, Shift or Win. Backspace clears it.">
            <Row label="RGB lighting on or off">
              <HotkeyField name="Lights" />
            </Row>
            <Row label="Screens on or off">
              <HotkeyField name="Screens" />
            </Row>
            <Row label="Everything off" hint="Lights, screens and monitors off until you move the mouse or press a key.">
              <HotkeyField name="AllOff" />
            </Row>
          </Section>
        )}

        {shown === 'microphone' && <Microphone />}

        {shown === 'keyboard' && (
          <Suspense fallback={null}>
            <KeyboardSettings />
          </Suspense>
        )}

        {shown === 'white' && (
          <Suspense fallback={null}>
            <WhiteCorrection />
          </Suspense>
        )}

        {shown === 'advanced' && (
          <>
            <Section title="Lyrics screen">
              <Row hint="Ultra-wide screens are found automatically." label="Screen">
                <Select size="small"
                  aria-label="Lyrics screen"
                  onChange={(Display) => update({ Display })}
                  options={[{ value: '', label: 'Automatic' }, ...app.displays.map((display) => ({ value: display.id, label: display.label }))]}
                  value={settings.Display}
                />
              </Row>
              <Toggle checked={settings.KeepWindowsOff} favourite={fav.setting('KeepWindowsOff')} description="Other programs' windows are moved to your main screen when they land on the lyrics screen." label="Keep windows off the lyrics screen" onChange={(KeepWindowsOff) => update({ KeepWindowsOff })} />
              <Row favourite={fav.setting('LyricOffsetSeconds')} hint="Raise it if lines light up late, lower it if they run early." label="Lyrics timing">
                <Range format={(value) => signed(value, 2, 's')} label="Lyrics timing" max={1.5} min={-1} onChange={(value) => update({ LyricOffsetSeconds: Math.round(value / 0.05) * 0.05 })} step={0.05} value={settings.LyricOffsetSeconds} />
              </Row>
              <Toggle checked={settings.KeepSpotifyPatched} description="Installs Spicetify, Marketplace and the Stagehand extension when they're missing, and patches Spotify again after it updates. Spotify restarts once, while nothing is playing." label="Keep Spotify patched" onChange={(KeepSpotifyPatched) => update({ KeepSpotifyPatched })} />
              <SpicetifyRepair />
            </Section>
            <BackupSection />
            <Section title="Sleep timer">
              <Row favourite={fav.setting('SleepFadeSeconds')} hint="How long the music takes to fade out before it pauses." label="Fade out">
                <Range format={(value) => `${value} s`} label="Sleep timer fade out" max={180} min={5} onChange={(SleepFadeSeconds) => update({ SleepFadeSeconds })} step={5} value={settings.SleepFadeSeconds} />
              </Row>
            </Section>
          </>
        )}

        {shown === 'diagnostics' && <DiagnosticsPanel />}

        {shown === 'about' && (
          <Section
            title={`Stagehand ${app.version}`}
            description="Synced lyrics, PC stats and case controls on a second screen."
            action={
              <div className="flex gap-2">
                <Button icon="external" size="small" variant="text" onClick={() => host.call('app.open', { url: 'https://github.com/Project-Graphite/stagehand' })}>
                  GitHub
                </Button>
                <Button icon="external" size="small" variant="text" onClick={() => host.call('app.open', { url: 'https://github.com/Project-Graphite/stagehand/blob/main/LICENSE' })}>
                  Licence
                </Button>
              </div>
            }
          >
            {howItWorks.map(([title, detail]) => (
              <Row hint={detail} key={title} label={title} />
            ))}
            <UpdateRow />
            <Note>MIT licence. Lyrics come from Spicy Lyrics and Spotify and belong to their rights holders. Kanji readings are derived from JMdict (EDRDG), CC BY-SA 4.0.</Note>
          </Section>
        )}
      </TabPanel>
    </div>
  );
}
