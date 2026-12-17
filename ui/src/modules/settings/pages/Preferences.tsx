import { Button, Note, PageHeader, Row, Section, Select, TabPanel, Tabs, Toggle } from '../../../shared/components/ui/index.ts';
import { useState } from 'react';
import { host } from '../../../shared/bridge/bridge.ts';
import { BackupSection } from '../components/Backup.tsx';
import { DiagnosticsPanel } from '../components/DiagnosticsPanel.tsx';
import { fav } from '../../../shared/utils/favourites.ts';
import { useHashTab } from '../../../shared/utils/hash.ts';
import { HotkeyField, Range } from '../../../shared/components/Controls.tsx';
import { signed } from '../../../shared/utils/format.ts';
import { UpdateRow } from '../../update/index.ts';
import { useLive, useStore } from '../../../shared/store/store.tsx';

const howItWorks = [
  ['Now playing', 'Windows media controls report the song, cover and position from any player, from Spotify to a browser tab.'],
  ['Lyrics', 'Lyrics show for Spotify only. The Spicetify extension hands over the word-by-word lyrics Spicy Lyrics has already loaded, or Spotify\'s own lines. Everything else shows its picture and title.'],
  ['PC stats', 'CPU and RAM readings come from Windows, GPU readings from the NVIDIA driver.'],
  ['Case', 'Lights and screens switch through L-Connect 3 on this PC, so it must be running.'],
  ['Privacy', 'Stagehand sends nothing about what you play. Lyrics reach it from Spotify on this PC.'],
];

type TabId = 'general' | 'shortcuts' | 'backup' | 'diagnostics' | 'about';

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

export function Preferences() {
  const { settings, update, app, setApp } = useStore();
  const { caseState } = useLive();
  const tabs: { value: TabId; label: string }[] = [
    { value: 'general', label: 'General' },
    ...(caseState.available ? [{ value: 'shortcuts' as const, label: 'Shortcuts' }] : []),
    { value: 'backup', label: 'Backup' },
    { value: 'diagnostics', label: 'Diagnostics' },
    { value: 'about', label: 'About' },
  ];
  const [shown = 'general', choose] = useHashTab(tabs.map((tab) => tab.value));

  return (
    <div className="grid gap-6">
      <PageHeader title="Settings" />
      <Tabs id="settings" label="Settings" onChange={choose} tabs={tabs} value={shown} />
      <TabPanel id="settings" value={shown}>

        {shown === 'general' && (
          <>
            <Section title="Startup">
              <Toggle checked={app.startWithWindows} label="Start with Windows" onChange={async (enabled) => setApp({ startWithWindows: await host.call('startup.set', { enabled }) })} />
              <Toggle checked={settings.ShowTrayIcon} favourite={fav.setting('ShowTrayIcon')} description="Without it, open Stagehand from the Start menu." label="Tray icon" onChange={(ShowTrayIcon) => update({ ShowTrayIcon })} />
            </Section>
            <Section title="Lyrics screen" description="Where the lyrics show, how you can reach that screen, and the Spotify patch that feeds it.">
              <Row hint="Ultra-wide screens are found automatically." label="Screen">
                <Select size="small"
                  aria-label="Lyrics screen"
                  onChange={(Display) => update({ Display })}
                  options={[{ value: '', label: 'Automatic' }, ...app.displays.map((display) => ({ value: display.id, label: display.label }))]}
                  value={settings.Display}
                />
              </Row>
              <Toggle checked={settings.KeepWindowsOff} favourite={fav.setting('KeepWindowsOff')} description="Other programs' windows are moved to your main screen when they land on the lyrics screen." label="Keep windows off the lyrics screen" onChange={(KeepWindowsOff) => update({ KeepWindowsOff })} />
              <Toggle
                checked={settings.KeepMouseOff}
                favourite={fav.setting('KeepMouseOff')}
                description="Turn it off to hover the lyrics screen for playback controls and click a lyric to jump to it."
                label="Keep the mouse off the lyrics screen"
                onChange={(KeepMouseOff) => update({ KeepMouseOff })}
              />
              {!settings.KeepMouseOff && <Toggle checked={settings.HoverControls} favourite={fav.setting('HoverControls')} description="Previous, play and next appear when the pointer is over the screen." label="Playback controls on hover" onChange={(HoverControls) => update({ HoverControls })} />}
              <Row favourite={fav.setting('LyricOffsetSeconds')} hint="Raise it if lines light up late, lower it if they run early." label="Lyrics timing">
                <Range format={(value) => signed(value, 2, 's')} label="Lyrics timing" max={1.5} min={-1} onChange={(value) => update({ LyricOffsetSeconds: Math.round(value / 0.05) * 0.05 })} step={0.05} value={settings.LyricOffsetSeconds} />
              </Row>
              <Toggle checked={settings.KeepSpotifyPatched} description="Installs Spicetify, Marketplace and the Stagehand extension when they're missing, and patches Spotify again after it updates. Spotify restarts once, while nothing is playing." label="Keep Spotify patched" onChange={(KeepSpotifyPatched) => update({ KeepSpotifyPatched })} />
              <SpicetifyRepair />
            </Section>
            <Section title="Sleep timer" description="Start one from Home.">
              <Row favourite={fav.setting('SleepFadeSeconds')} hint="How long the music takes to fade out before it pauses." label="Fade out">
                <Range format={(value) => `${value} s`} label="Sleep timer fade out" max={180} min={5} onChange={(SleepFadeSeconds) => update({ SleepFadeSeconds })} step={5} value={settings.SleepFadeSeconds} />
              </Row>
              {caseState.available && <Toggle checked={settings.SleepLights} favourite={fav.setting('SleepLights')} label="Then turn off the case lights" onChange={(SleepLights) => update({ SleepLights })} />}
              {caseState.available && <Toggle checked={settings.SleepScreens} favourite={fav.setting('SleepScreens')} label="Then turn off the case screens" onChange={(SleepScreens) => update({ SleepScreens })} />}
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

        {shown === 'backup' && <BackupSection />}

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
