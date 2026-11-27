import { Button, Meter, PageHeader, Select, Toggle } from '@project-graphite/ui';
import { host } from '../bridge.ts';
import { ProfilePicker, ThemePicker } from '../components/Lighting.tsx';
import { LivePreview } from '../components/LivePreview.tsx';
import { NowPlayingCard } from '../components/NowPlayingCard.tsx';
import { Row, Section } from '../components/Section.tsx';
import { time } from '../format.ts';
import { usePc, useSleep, useStore } from '../store.tsx';

const sleepChoices = [
  [15, '15 min'],
  [30, '30 min'],
  [60, '1 hour'],
  [120, '2 hours'],
] as const;

function CaseSwitches() {
  const { caseState, setCaseState, settings, update } = useStore();
  if (!caseState.available) return null;
  return (
    <Section title="Case">
      <Toggle checked={!caseState.lightsOff} label="RGB lighting" onChange={async (on) => setCaseState(await host.call('case.setLights', { on }))} />
      <Toggle checked={!caseState.screensOff} description="Screens can take a few seconds to switch." label="Screens" onChange={async (on) => setCaseState(await host.call('case.setScreens', { on }))} />
      <Toggle checked={settings.MusicSync} description="Lights follow the music while it plays." label="Music-synced lighting" onChange={(MusicSync) => update({ MusicSync })} />
      <ProfilePicker />
      <ThemePicker />
    </Section>
  );
}

function SceneSwitch() {
  const { settings, setSettings } = useStore();
  return (
    <Section
      title="Case screen scene"
      description="Stagehand picks the scene by itself. Choose one here to keep it on screen."
      action={settings.SceneOverride && (
        <Button size="small" variant="text" onClick={async () => setSettings(await host.call('scene.apply', { id: '' }))}>
          Back to automatic
        </Button>
      )}
    >
      <Row hint={settings.SceneOverride ? 'Kept on screen until you go back to automatic.' : 'Changes with the music and your automations.'} label="Show">
        <Select size="small"
          aria-label="Scene on the case screen"
          onChange={async (id) => setSettings(await host.call('scene.apply', { id }))}
          options={[{ value: '', label: 'Automatic' }, ...settings.Scenes.map((scene) => ({ value: scene.Id, label: scene.Name }))]}
          value={settings.SceneOverride}
        />
      </Row>
    </Section>
  );
}

function SleepTimer() {
  const { caseState, settings, update } = useStore();
  const [sleep, setSleep] = useSleep();
  return (
    <Section
      title="Sleep timer"
      description={sleep.until ? `The music fades out and pauses at ${time(sleep.until)}.` : 'Fade the music out and pause it after a while.'}
      action={sleep.until && (
        <Button size="small" variant="text" onClick={async () => setSleep(await host.call('sleep.cancel'))}>
          Cancel timer
        </Button>
      )}
    >
      <div className="panel-row flex flex-wrap gap-2">
        {sleepChoices.map(([minutes, label]) => (
          <Button key={minutes} size="small" variant="secondary" onClick={async () => setSleep(await host.call('sleep.start', { minutes }))}>
            {label}
          </Button>
        ))}
      </div>
      {caseState.available && <Toggle checked={settings.SleepLights} label="Then turn off the case lights" onChange={(SleepLights) => update({ SleepLights })} />}
      {caseState.available && <Toggle checked={settings.SleepScreens} label="Then turn off the case screens" onChange={(SleepScreens) => update({ SleepScreens })} />}
    </Section>
  );
}

function Pc() {
  const pc = usePc();
  const { app } = useStore();
  if (!pc) return null;
  const hot = pc.GpuTemperature !== null && pc.GpuTemperature >= app.hotGpuTemperature;
  const tiles = [
    { label: 'CPU', value: pc.CpuLoad === null ? '—' : `${pc.CpuLoad.toFixed(0)}%`, detail: pc.CpuName, fraction: (pc.CpuLoad ?? 0) / 100 },
    pc.GpuName && { label: 'GPU', value: pc.GpuTemperature === null ? '—' : `${pc.GpuTemperature}°`, detail: [pc.GpuLoad !== null && `${pc.GpuLoad.toFixed(0)}%`, pc.GpuPowerWatts !== null && `${pc.GpuPowerWatts.toFixed(0)} W`].filter(Boolean).join(' · '), fraction: (pc.GpuLoad ?? 0) / 100, hot },
    pc.VramTotalGb && { label: 'VRAM', value: `${(pc.VramUsedGb ?? 0).toFixed(1)} GB`, detail: `of ${pc.VramTotalGb.toFixed(0)} GB`, fraction: (pc.VramUsedGb ?? 0) / pc.VramTotalGb },
    { label: 'RAM', value: `${pc.RamUsedGb.toFixed(1)} GB`, detail: `of ${pc.RamTotalGb.toFixed(0)} GB`, fraction: pc.RamTotalGb ? pc.RamUsedGb / pc.RamTotalGb : 0 },
  ].filter((tile) => !!tile);
  return (
    <section className="grid grid-cols-2 gap-3 lg:grid-cols-4">
      {tiles.map((tile) => (
        <div className="grid gap-2 rounded-(--radius-panel) border border-line bg-surface/60 p-4" key={tile.label}>
          <p className="mono-sm text-muted">{tile.label}</p>
          <p className={`text-title ${'hot' in tile && tile.hot ? 'text-danger' : 'text-ink'}`}>{tile.value}</p>
          <Meter label={tile.label} value={Math.min(1, tile.fraction)} />
          <p className="truncate text-micro text-muted">{tile.detail}</p>
        </div>
      ))}
    </section>
  );
}

export function Home() {
  return (
    <div className="grid gap-8">
      <PageHeader title="Home" />
      <LivePreview />
      <NowPlayingCard />
      <Pc />
      <SceneSwitch />
      <CaseSwitches />
      <SleepTimer />
    </div>
  );
}
