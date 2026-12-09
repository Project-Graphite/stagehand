import { Button, Icon, Meter, OptionGrid, OptionTile, PageHeader, Section, SectionHeading, SegmentedControl, Toggle } from '../../../shared/components/ui/index.ts';
import { host } from '../../../shared/bridge/bridge.ts';
import { Favourites } from '../components/Favourites.tsx';
import { ProfilePicker } from '../components/Lighting.tsx';
import { LivePreview } from '../../../shared/components/LivePreview.tsx';
import { NowPlayingCard } from '../components/NowPlayingCard.tsx';
import { SceneThumb } from '../../../shared/components/SceneCanvas.tsx';
import { ThemesStrip } from '../../../shared/components/Themes.tsx';
import { fav, sleepChoices } from '../../../shared/utils/favourites.ts';
import { time } from '../../../shared/utils/format.ts';
import { useLive, usePc, useSleep, useStore } from '../../../shared/store/store.tsx';

function CaseSwitches() {
  const { caseState, setCaseState } = useLive();
  if (!caseState.available) return null;
  return (
    <Section title="Case">
      <Toggle checked={!caseState.lightsOff} favourite={fav.caseLights} label="RGB lighting" onChange={async (on) => setCaseState(await host.call('case.setLights', { on }))} />
      <Toggle checked={!caseState.screensOff} description="The fan, cooler and 9.2″ screens. They can take a few seconds to switch." favourite={fav.caseScreens} label="Screens" onChange={async (on) => setCaseState(await host.call('case.setScreens', { on }))} />
    </Section>
  );
}

function Lighting() {
  const { settings, update } = useStore();
  const { caseState } = useLive();
  if (!caseState.available) return null;
  return (
    <Section title="Lighting">
      <Toggle checked={settings.MusicSync} description="Lights follow the music while it plays." favourite={fav.setting('MusicSync')} label="Music-synced lighting" onChange={(MusicSync) => update({ MusicSync })} />
      <ProfilePicker />
    </Section>
  );
}

function SceneSwitch() {
  const { settings, setSettings } = useStore();
  const choose = async (id: string) => setSettings(await host.call('scene.apply', { id }));
  return (
    <section className="grid content-start gap-2.5">
      <SectionHeading description={settings.SceneOverride ? 'Kept on screen until you go back to automatic.' : 'Stagehand picks it from the music and your automations.'} title="Case screen scene" />
      <OptionGrid min="8rem">
        <OptionTile label="Automatic" onSelect={() => choose('')} selected={!settings.SceneOverride}>
          <Icon className="text-muted" name="repeat" size={18} />
        </OptionTile>
        {settings.Scenes.map((scene) => (
          <OptionTile favourite={fav.scene(scene.Id)} key={scene.Id} label={scene.Name} onSelect={() => choose(scene.Id)} selected={settings.SceneOverride === scene.Id}>
            <SceneThumb scene={scene} />
          </OptionTile>
        ))}
      </OptionGrid>
    </section>
  );
}

function SleepTimer() {
  const { settings, update } = useStore();
  const { caseState } = useLive();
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
      <div className="panel-row">
        <SegmentedControl<string>
          label="Start a sleep timer"
          onChange={async (minutes) => setSleep(await host.call('sleep.start', { minutes: Number(minutes) }))}
          options={sleepChoices.map(([minutes, label]) => ({ value: String(minutes), label, favourite: fav.sleep(minutes) }))}
          size="small"
          value=""
        />
      </div>
      {caseState.available && <Toggle checked={settings.SleepLights} favourite={fav.setting('SleepLights')} label="Then turn off the case lights" onChange={(SleepLights) => update({ SleepLights })} />}
      {caseState.available && <Toggle checked={settings.SleepScreens} favourite={fav.setting('SleepScreens')} label="Then turn off the case screens" onChange={(SleepScreens) => update({ SleepScreens })} />}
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
    <section className="grid grid-cols-4 gap-3">
      {tiles.map((tile) => (
        <div className="panel grid gap-2 p-4" key={tile.label}>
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
    <div className="grid gap-6">
      <PageHeader
        actions={
          <Button icon="edit" onClick={() => (location.hash = '#/screen?edit=idle')}>
            Edit idle screen
          </Button>
        }
        title="Home"
      />
      <LivePreview />
      <NowPlayingCard />
      <Favourites />
      <ThemesStrip />
      <div className="grid grid-cols-2 items-start gap-x-4 gap-y-6">
        <SceneSwitch />
        <SleepTimer />
        <CaseSwitches />
        <Lighting />
      </div>
      <Pc />
    </div>
  );
}
