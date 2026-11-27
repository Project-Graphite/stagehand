import { Button, PageHeader, Select, Toggle } from '@project-graphite/ui';
import { host } from '../bridge.ts';
import { HotkeyField, Range } from '../components/Controls.tsx';
import { Note, Row, Section } from '../components/Section.tsx';
import { signed } from '../format.ts';
import { useStore } from '../store.tsx';

const howItWorks = [
  ['Now playing', 'Windows media controls report the song, cover and position from any player, from Spotify to a browser tab.'],
  ['Lyrics', 'Time-synced lyrics come from LRCLIB, or from Spotify through the Spicetify extension, and are cached on this PC.'],
  ['PC stats', 'CPU and RAM readings come from Windows, GPU readings from the NVIDIA driver.'],
  ['Case', 'Lights and screens switch through L-Connect 3 on this PC, so it must be running.'],
  ['Privacy', 'Only the song title, artist, album and length leave this PC, to look up lyrics on LRCLIB.'],
];

export function Preferences() {
  const { settings, update, app, setApp, caseState } = useStore();

  return (
    <div className="grid gap-8">
      <PageHeader title="Settings" />

      <Section title="General">
        <Toggle checked={app.startWithWindows} label="Start with Windows" onChange={async (enabled) => setApp({ startWithWindows: await host.call('startup.set', { enabled }) })} />
        <Toggle checked={settings.ShowTrayIcon} description="Without it, open Stagehand from the Start menu." label="Tray icon" onChange={(ShowTrayIcon) => update({ ShowTrayIcon })} />
        <Toggle
          checked={settings.KeepMouseOff}
          description="Turn it off to hover the lyrics screen for playback controls and click a lyric to jump to it."
          label="Keep the mouse off the lyrics screen"
          onChange={(KeepMouseOff) => update({ KeepMouseOff })}
        />
      </Section>

      {caseState.available && (
        <Section title="Shortcuts" description="Click one, then press the keys with Ctrl, Alt, Shift or Win. Backspace clears it.">
          <Row label="RGB lighting on or off">
            <HotkeyField name="Lights" />
          </Row>
          <Row label="Screens on or off">
            <HotkeyField name="Screens" />
          </Row>
        </Section>
      )}

      {app.hasMic && (
        <Section title="Microphone" description="Saved inside the mic, so it applies in every app.">
          <Row label="Gain">
            <Range format={(value) => signed(value, 1, 'dB')} label="Microphone gain" max={12} min={-20} onChange={(MicGainDb) => update({ MicGainDb })} step={0.5} value={settings.MicGainDb ?? app.micGainDb ?? 0} />
          </Row>
        </Section>
      )}

      <Section title="Advanced">
        <Row label="Lyrics screen" hint="Ultra-wide screens are found automatically.">
          <Select size="small"
            aria-label="Lyrics screen"
            onChange={(Display) => update({ Display })}
            options={[{ value: '', label: 'Automatic' }, ...app.displays.map((display) => ({ value: display.id, label: display.label }))]}
            value={settings.Display}
          />
        </Row>
        <Row label="Lyrics timing" hint="Raise it if lines light up late, lower it if they run early.">
          <Range format={(value) => signed(value, 2, 's')} label="Lyrics timing" max={1.5} min={-1} onChange={(value) => update({ LyricOffsetSeconds: Math.round(value / 0.05) * 0.05 })} step={0.05} value={settings.LyricOffsetSeconds} />
        </Row>
      </Section>

      <Section
        title="About"
        description={`Stagehand ${app.version}. Synced lyrics, PC stats and case controls on a second screen.`}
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
          <Row hint={detail} key={title} label={title}>
            {null}
          </Row>
        ))}
        <Note>MIT licence. Lyrics come from LRCLIB and belong to their rights holders. Kanji readings are derived from JMdict (EDRDG), CC BY-SA 4.0.</Note>
      </Section>

      <div className="flex items-center justify-between rounded-(--radius-panel) border border-line p-4">
        <div>
          <p className="text-body text-ink">Stop Stagehand</p>
          <p className="text-small text-muted">Closes the lyrics screen and the background agent until you open Stagehand again.</p>
        </div>
        <Button variant="danger" onClick={() => host.call('app.stop')}>
          Stop
        </Button>
      </div>
    </div>
  );
}
