import { Disclosure, PageHeader, SectionHeading, TabPanel, Tabs, Toggle } from '../../../shared/components/ui/index.ts';
import { host, type CaseDevice, type Settings } from '../../../shared/bridge/bridge.ts';
import { DeviceMissing } from '../../../shared/components/DeviceMissing.tsx';
import { fav } from '../../../shared/utils/favourites.ts';
import { useHashTab } from '../../../shared/utils/hash.ts';
import { ThemesSection } from '../../../shared/components/Themes.tsx';
import { AmbientPanel } from '../components/AmbientPanel.tsx';
import { MusicSyncPanel } from '../../../shared/components/MusicSyncPanel.tsx';
import { ProfileCards } from '../../../shared/components/ProfileCards.tsx';
import { ProfileEditor } from '../components/ProfileEditor.tsx';
import { WhiteCorrection } from '../components/WhiteCorrection.tsx';
import { ids } from '../../../shared/utils/format.ts';
import { useLive, useStore } from '../../../shared/store/store.tsx';

type Tab = 'profiles' | 'themes' | 'music' | 'ambient' | 'white';

function PowerScope({ title, devices, field }: { title: string; devices: CaseDevice[]; field: 'LightsExcluded' | 'ScreensExcluded' }) {
  const { settings, update } = useStore();
  if (devices.length === 0) return null;
  const excluded = ids(settings[field]);
  const set = (id: string, included: boolean) => {
    if (included) excluded.delete(id);
    else excluded.add(id);
    update({ [field]: [...excluded].join(',') } as Partial<Settings>);
  };
  return (
    <div>
      <p className="px-4 pt-3 text-small text-muted">{title}</p>
      {devices.map((device) => (
        <Toggle checked={!excluded.has(device.id)} key={device.id} label={device.name} onChange={(included) => set(device.id, included)} />
      ))}
    </div>
  );
}

function Profiles() {
  const { lighting } = useLive();
  return (
    <div className="grid gap-8">
      <section className="grid gap-3">
        <SectionHeading description="A profile remembers the effect, colours, speed, brightness and direction of every light. It comes back after lights off, music sync and automations." title="Profiles" />
        <ProfileCards />
        {lighting && lighting.profiles.length === 0 && <p className="text-small text-muted">No profiles yet. Create one to control every light from here; until then the lights keep what L-Connect last set.</p>}
      </section>
      <ProfileEditor />
    </div>
  );
}

const caseTabs: { value: Tab; label: string }[] = [
  { value: 'profiles', label: 'Profiles' },
  { value: 'themes', label: 'Themes' },
  { value: 'music', label: 'Music sync' },
  { value: 'ambient', label: 'Ambient' },
];

export function Lights() {
  const { app } = useStore();
  const { caseState, setCaseState } = useLive();
  const tabs = [...(caseState.available ? caseTabs : []), ...(caseState.available || app.keyboard || app.micLights ? [{ value: 'white' as const, label: 'White correction' }] : [])];
  const [tab, setTab] = useHashTab(tabs.map((candidate) => candidate.value));

  return (
    <div className="grid gap-6">
      <PageHeader title="Lighting">Profiles, whole-rig themes, music sync and white correction.</PageHeader>
      {caseState.available ? (
        <div className="grid gap-2.5">
          <div className="panel-rows">
            <Toggle checked={!caseState.lightsOff} favourite={fav.caseLights} label="RGB lighting" onChange={async (on) => setCaseState(await host.call('case.setLights', { on }))} />
            <Toggle checked={!caseState.screensOff} description="The fan, cooler and 9.2″ screens. They can take a few seconds to switch." favourite={fav.caseScreens} label="Screens" onChange={async (on) => setCaseState(await host.call('case.setScreens', { on }))} />
          </div>
          {(caseState.lightDevices.length > 0 || caseState.screenDevices.length > 0) && (
            <Disclosure description="Untick anything the switches should leave alone." title="What the switches control">
              <PowerScope devices={caseState.lightDevices} field="LightsExcluded" title="Lighting devices" />
              <PowerScope devices={caseState.screenDevices} field="ScreensExcluded" title="Screens" />
            </Disclosure>
          )}
        </div>
      ) : (
        <DeviceMissing icon="sparkles" onRetry={async () => setCaseState(await host.call('case.get'))} title="L-Connect 3 isn't running">
          Stagehand switches the case lights and screens through Lian Li L-Connect 3. Start it, then try again.
        </DeviceMissing>
      )}
      {tab && (
        <>
          <Tabs id="lights" label="Lighting sections" onChange={setTab} tabs={tabs} value={tab} />
          <TabPanel id="lights" value={tab}>
            {tab === 'profiles' && <Profiles />}
            {tab === 'themes' && <ThemesSection />}
            {tab === 'music' && <MusicSyncPanel />}
            {tab === 'ambient' && <AmbientPanel />}
            {tab === 'white' && <WhiteCorrection />}
          </TabPanel>
        </>
      )}
    </div>
  );
}
