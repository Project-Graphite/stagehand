import { Button, Icon, Meter, OptionGrid, OptionTile, PageHeader, SectionHeading, SegmentedControl, Switch, type IconName } from '../../../shared/components/ui/index.ts';
import type { ReactNode } from 'react';
import { host } from '../../../shared/bridge/bridge.ts';
import { Favourites } from '../components/Favourites.tsx';
import { NowPlayingCard } from '../components/NowPlayingCard.tsx';
import { SceneThumb } from '../../../shared/components/SceneCanvas.tsx';
import { fav, sleepChoices } from '../../../shared/utils/favourites.ts';
import { time } from '../../../shared/utils/format.ts';
import { useLive, usePc, useSleep, useStore } from '../../../shared/store/store.tsx';

function QuickTile({ icon, label, detail, favourite, wide, children }: { icon: IconName; label: string; detail: string; favourite?: string; wide?: boolean; children: ReactNode }) {
  return (
    <div className={`panel grid content-between gap-3 p-3 ${wide ? 'col-span-2' : ''}`} data-fav={favourite}>
      <div className="flex min-w-0 items-center gap-2">
        <Icon className="shrink-0 text-muted" name={icon} size={16} />
        <span className="truncate text-body">{label}</span>
      </div>
      <div className="flex min-h-8 items-center justify-between gap-3">
        <span className="truncate text-small text-muted">{detail}</span>
        {children}
      </div>
    </div>
  );
}

function QuickControls() {
  const { settings, update } = useStore();
  const { caseState, setCaseState } = useLive();
  const [sleep, setSleep] = useSleep();
  return (
    <section className="grid grid-cols-5 gap-3">
      {caseState.available && (
        <>
          <QuickTile detail={caseState.lightsOff ? 'Off' : 'On'} favourite={fav.caseLights} icon="sparkles" label="RGB lighting">
            <Switch checked={!caseState.lightsOff} label="RGB lighting" onChange={async (on) => setCaseState(await host.call('case.setLights', { on }))} />
          </QuickTile>
          <QuickTile detail={caseState.screensOff ? 'Off' : 'On'} favourite={fav.caseScreens} icon="panel" label="Screens">
            <Switch checked={!caseState.screensOff} label="Screens" onChange={async (on) => setCaseState(await host.call('case.setScreens', { on }))} />
          </QuickTile>
          <QuickTile detail={settings.MusicSync ? 'On' : 'Off'} favourite={fav.setting('MusicSync')} icon="music" label="Music sync">
            <Switch checked={settings.MusicSync} label="Music-synced lighting" onChange={(MusicSync) => update({ MusicSync })} />
          </QuickTile>
        </>
      )}
      <QuickTile detail={sleep.until ? `Pauses at ${time(sleep.until)}` : ''} icon="clock" label="Sleep timer" wide>
        {sleep.until ? (
          <Button size="small" variant="text" onClick={async () => setSleep(await host.call('sleep.cancel'))}>
            Cancel timer
          </Button>
        ) : (
          <SegmentedControl<string>
            label="Start a sleep timer"
            onChange={async (minutes) => setSleep(await host.call('sleep.start', { minutes: Number(minutes) }))}
            options={sleepChoices.map(([minutes, label]) => ({ value: String(minutes), label, favourite: fav.sleep(minutes) }))}
            size="small"
            value=""
          />
        )}
      </QuickTile>
    </section>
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
      <QuickControls />
      <NowPlayingCard />
      <SceneSwitch />
      <Favourites />
      <Pc />
    </div>
  );
}
