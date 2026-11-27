import { EmptyState, PageHeader, SegmentedControl, Toggle } from '@project-graphite/ui';
import { host, type CaseDevice, type Settings } from '../bridge.ts';
import { ProfilePicker, ThemesSection } from '../components/Lighting.tsx';
import { ProfileEditor } from '../components/ProfileEditor.tsx';
import { Note, Row, Section } from '../components/Section.tsx';
import { ids } from '../format.ts';
import { useStore } from '../store.tsx';

function Devices({ title, devices, field }: { title: string; devices: CaseDevice[]; field: 'LightsExcluded' | 'ScreensExcluded' }) {
  const { settings, update } = useStore();
  if (devices.length === 0) return null;
  const excluded = ids(settings[field]);
  const set = (id: string, included: boolean) => {
    if (included) excluded.delete(id);
    else excluded.add(id);
    update({ [field]: [...excluded].join(',') } as Partial<Settings>);
  };
  return (
    <Section title={title} description="What the switch turns off.">
      {devices.map((device) => (
        <Toggle checked={!excluded.has(device.id)} key={device.id} label={device.name} onChange={(included) => set(device.id, included)} />
      ))}
    </Section>
  );
}

export function Lights() {
  const { caseState, setCaseState, lighting, settings, update } = useStore();

  if (!caseState.available) {
    return (
      <div className="grid gap-8">
        <PageHeader title="Lights" />
        <EmptyState icon="sparkles" title="L-Connect 3 isn't running" variant="page">
          Stagehand switches the case lights and screens through Lian Li L-Connect 3. Start it, then reopen this page.
        </EmptyState>
      </div>
    );
  }

  return (
    <div className="grid gap-8">
      <PageHeader title="Lights" />
      <Section title="Power" description="These switch right away.">
        <Toggle checked={!caseState.lightsOff} label="RGB lighting" onChange={async (on) => setCaseState(await host.call('case.setLights', { on }))} />
        <Toggle checked={!caseState.screensOff} description="Screens can take a few seconds to switch." label="Screens" onChange={async (on) => setCaseState(await host.call('case.setScreens', { on }))} />
      </Section>

      <Section title="Colour profile" description="A profile remembers the effect, colours, speed, brightness and direction of every light. It comes back after lights off, music sync and automations.">
        <ProfilePicker manage />
        {lighting && lighting.profiles.length === 0 && <Note>No profiles yet. Create one to control every light from here; until then the lights keep what L-Connect last set.</Note>}
      </Section>
      <ProfileEditor />
      <ThemesSection />

      <Section title="Music sync" description="While music plays, the motherboard, RAM and GPU lights follow it LED by LED. Your normal lighting comes back when it stops.">
        <Toggle checked={settings.MusicSync} label="Sync lights to music" onChange={(MusicSync) => update({ MusicSync })} />
        <Row label="Effect">
          <SegmentedControl
            label="Effect"
            onChange={(MusicSyncMode) => update({ MusicSyncMode })}
            options={(['Spectrum', 'Pulse', 'Wave', 'Meter'] as const).map((value) => ({ value, label: value }))}
            value={settings.MusicSyncMode}
          />
        </Row>
        <Toggle
          checked={settings.MusicSyncFans}
          description="They glow with the loudness, one colour each, about once a second."
          disabled={!settings.MusicSync}
          label="Fans and cooler follow along"
          onChange={(MusicSyncFans) => update({ MusicSyncFans })}
        />
      </Section>

      <Devices devices={caseState.lightDevices} field="LightsExcluded" title="Lighting devices" />
      <Devices devices={caseState.screenDevices} field="ScreensExcluded" title="Screens" />
    </div>
  );
}
