import './music-sync.css';
import { useMemo, type CSSProperties } from 'react';
import { Disclosure, Icon, OptionGrid, OptionTile, Row, SectionHeading, SegmentedControl, Select, Toggle, ColorSwatches } from './ui/index.ts';
import { fav } from '../utils/favourites.ts';
import { Range } from './Controls.tsx';
import { MirrorStatus } from './LightingLink.tsx';
import type { Settings } from '../bridge/bridge.ts';
import { deviceEffect, rainbowStops } from '../utils/lighting.ts';
import { preview } from '../bridge/livePreview.ts';
import { ledColours } from '../constants/palettes.ts';
import { useLive, useStore } from '../store/store.tsx';

type Mode = Settings['MusicSyncMode'];
type Source = 'Default' | 'Cover' | 'Profile' | 'Custom';
type FanChoice = 'Animated' | 'Brightness' | 'Off';

const modes: { value: Mode; hint: string }[] = [
  { value: 'Spectrum', hint: 'Every LED is a frequency band.' },
  { value: 'Pulse', hint: 'Everything breathes with the beat.' },
  { value: 'Wave', hint: 'Beats ripple out along the strip.' },
  { value: 'Meter', hint: 'A level bar that rises with loudness.' },
];

const fanEffects = [
  { value: '4', label: 'Breathing' },
  { value: '6', label: 'Meteor' },
  { value: '5', label: 'Runway' },
  { value: '11', label: 'Wave' },
  { value: '12', label: 'Meteor shower' },
  { value: '16', label: 'Disco' },
  { value: '21', label: 'Blow up' },
  { value: '27', label: 'Heartbeat' },
  { value: '30', label: 'Ripple' },
  { value: '26', label: 'Echo' },
  { value: '1', label: 'Rainbow' },
];

const sourceOf = (colour: string): Source => (colour === 'Default' || colour === 'Cover' || colour === 'Profile' ? colour : 'Custom');

const bars = Array.from({ length: 16 }, (_, index) => index);

export function SyncStrip({ mode, colour }: { mode: Mode; colour: string | null }) {
  return (
    <div aria-hidden="true" className="sync-strip" data-mode={mode} style={{ ['--sync' as string]: colour ?? rainbowStops[0] }}>
      {bars.map((index) => (
        <i key={index} style={{ ['--i' as string]: index, ...(colour === null && { ['--bar' as string]: `hsl(${index * 17} 85% 58%)` }) } as CSSProperties} />
      ))}
    </div>
  );
}

function paletteOf(profileColours: string[]) {
  return profileColours.length > 0 ? `linear-gradient(90deg, ${profileColours.join(', ')})` : undefined;
}

export function MusicSyncPanel() {
  const { settings, update } = useStore();
  const { lighting } = useLive();
  const source = sourceOf(settings.MusicSyncColor);
  const custom = /^#[0-9a-f]{6}$/i.test(settings.MusicSyncColor) ? settings.MusicSyncColor : null;
  const previewColour = source === 'Custom' && custom ? custom : source === 'Profile' || source === 'Cover' ? '#E8B84B' : null;
  const fans: FanChoice = settings.MusicSyncFans ? settings.MusicSyncFanStyle : 'Off';

  const profileColours = useMemo(() => {
    const profile = lighting?.profiles.find((candidate) => candidate.Id === lighting.activeProfile);
    if (!profile) return [];
    const colours = profile.Devices.filter((device) => device.Included).flatMap((device) => deviceEffect(profile, device).Colors);
    return [...new Set(colours.map((colour) => colour.toUpperCase()))].slice(0, 6);
  }, [lighting]);
  const hasProfile = Boolean(lighting?.profiles.some((profile) => profile.Id === lighting.activeProfile && profile.Devices.length > 0));

  return (
    <div className="grid gap-6">
      <div className="grid gap-2.5">
        <SectionHeading description="While music plays, the motherboard, RAM and GPU lights follow it LED by LED. Your normal lighting comes back when it stops." title="Music sync" />
        <div className="panel-rows">
          <Toggle checked={settings.MusicSync} favourite={fav.setting('MusicSync')} label="Sync lights to music" onChange={(MusicSync) => update({ MusicSync })} />
          {settings.MusicSync && <MirrorStatus effect="music" />}
        </div>
      </div>

      <div className="grid gap-2.5">
        <SectionHeading title="Effect" />
        <OptionGrid min="11rem">
          {modes.map((mode) => (
            <OptionTile
              favourite={fav.setting('MusicSyncMode')}
              key={mode.value}
              label={
                <span className="sync-label">
                  {mode.value}
                  <span>{mode.hint}</span>
                </span>
              }
              onSelect={() => update({ MusicSyncMode: mode.value })}
              selected={settings.MusicSyncMode === mode.value}
            >
              <SyncStrip colour={mode.value === 'Spectrum' && (source === 'Default' || settings.MusicSyncColor === 'Rainbow') ? null : previewColour ?? '#E8B84B'} mode={mode.value} />
            </OptionTile>
          ))}
        </OptionGrid>
      </div>

      <div className="grid gap-2.5">
        <SectionHeading description="Where the colours come from." title="Colours" />
        <OptionGrid min="11rem">
          <OptionTile
            label={
              <span className="sync-label">
                Classic
                <span>Rainbow for Spectrum, the screen's accent colour for the rest.</span>
              </span>
            }
            onSelect={() => update({ MusicSyncColor: 'Default' })}
            selected={source === 'Default'}
          >
            <div className="sync-chip" style={{ ['--chip' as string]: `linear-gradient(90deg, ${rainbowStops.join(', ')})` }} />
          </OptionTile>
          <OptionTile
            label={
              <span className="sync-label">
                Song cover
                <span>Takes its colour from the album art and changes with every song.</span>
              </span>
            }
            onSelect={() => update({ MusicSyncColor: 'Cover' })}
            selected={source === 'Cover'}
          >
            <div className="sync-chip">
              <Icon name="disc" size={16} />
            </div>
          </OptionTile>
          <OptionTile
            label={
              <span className="sync-label">
                My profile
                <span>Each light keeps its profile colours. The music drives brightness and motion.</span>
              </span>
            }
            onSelect={() => update({ MusicSyncColor: 'Profile' })}
            selected={source === 'Profile'}
          >
            <div className="sync-chip" style={{ ['--chip' as string]: paletteOf(profileColours) }} />
          </OptionTile>
          <OptionTile
            label={
              <span className="sync-label">
                Custom
                <span>One colour you pick, or a rainbow.</span>
              </span>
            }
            onSelect={() => update({ MusicSyncColor: custom ?? ledColours[4]! })}
            selected={source === 'Custom'}
          >
            <div className="sync-chip" style={{ ['--chip' as string]: settings.MusicSyncColor === 'Rainbow' ? `linear-gradient(90deg, ${rainbowStops.join(', ')})` : (custom ?? ledColours[4]) }} />
          </OptionTile>
        </OptionGrid>
        {source === 'Custom' && (
          <div className="panel-rows">
            <Row label="Colour">
              <ColorSwatches colors={ledColours} label="Music sync colour" onChange={(MusicSyncColor) => update({ MusicSyncColor })} value={custom ?? ''} />
              <button
                aria-label="Rainbow"
                aria-pressed={settings.MusicSyncColor === 'Rainbow'}
                className="swatch"
                onClick={() => update({ MusicSyncColor: 'Rainbow' })}
                style={{ background: `conic-gradient(${rainbowStops.join(', ')})` }}
                title="Rainbow"
                type="button"
              />
            </Row>
          </div>
        )}
        {source === 'Profile' && (
          <p className="text-small text-muted">
            {hasProfile
              ? 'Lights using Rainbow, Rainbow morph or Twinkle have no colour of their own, so they use the song cover colour.'
              : 'There is no active lighting profile yet, so every light uses the song cover colour until you apply one.'}
          </p>
        )}
      </div>

      <div className="grid gap-2.5">
        <SectionHeading description="The wireless fans show a change about a second after it's sent, so they change on the first beat of a bar. The cooler reacts at once and pulses with every beat." title="Fans and cooler" />
        <div className="panel-rows">
          <Row hint={fans === 'Animated' ? 'Each part of the song keeps one effect, which changes when the song moves to a new part or drops. Speed follows the tempo, and brightness and colour change on the bar.' : fans === 'Brightness' ? 'One colour each. The fans follow the loudness bar by bar and the cooler flashes on the beat.' : 'They keep your profile while music plays.'} label="Behaviour">
            <SegmentedControl<FanChoice>
              label="Fans and cooler behaviour"
              onChange={(choice) => update(choice === 'Off' ? { MusicSyncFans: false } : { MusicSyncFans: true, MusicSyncFanStyle: choice })}
              options={[
                { value: 'Animated', label: 'Animated' },
                { value: 'Brightness', label: 'Brightness only' },
                { value: 'Off', label: 'Off' },
              ]}
              value={fans}
            />
          </Row>
          {fans === 'Animated' && (
            <Row hint="Auto uses Breathing for calm parts, Meteor for steady ones, Runway for driving ones and Blow up for drops." label="Effect">
              <Select
                label="Fan effect"
                onChange={(value) => update({ MusicSyncFanEffect: Number(value) })}
                options={[{ value: '0', label: 'Auto (by energy)' }, ...fanEffects]}
                value={String(settings.MusicSyncFanEffect)}
              />
            </Row>
          )}
          {fans !== 'Off' && (
            <Row favourite={fav.setting('MusicSyncFanIntensity')} label="Intensity">
              <Range format={(value) => `${Math.round(value * 100)}%`} label="Fan and cooler intensity" max={1} min={0.2} onChange={(MusicSyncFanIntensity) => update({ MusicSyncFanIntensity })} step={0.05} value={settings.MusicSyncFanIntensity} />
            </Row>
          )}
        </div>
      </div>

      <Disclosure description="Sensitivity, smoothing and a brightness cap." title="Fine-tune">
        <Row favourite={fav.setting('MusicSyncSensitivity')} hint="Higher picks up quieter parts of the music." label="Sensitivity">
          <Range format={(value) => `${value.toFixed(2)}×`} label="Sensitivity" max={2} min={0.5} onChange={(MusicSyncSensitivity) => update({ MusicSyncSensitivity })} step={0.05} value={settings.MusicSyncSensitivity} />
        </Row>
        <Row favourite={fav.setting('MusicSyncSmoothing')} hint="How slowly the lights fade after a sound." label="Smoothing">
          <Range format={(value) => `${value.toFixed(2)} s`} label="Smoothing" max={0.5} min={0.04} onChange={(MusicSyncSmoothing) => update({ MusicSyncSmoothing })} step={0.01} value={settings.MusicSyncSmoothing} />
        </Row>
        <Row favourite={fav.setting('MusicSyncBrightness')} hint="The brightest the lights are allowed to get." label="Brightness cap">
          <Range format={(value) => `${Math.round(value * 100)}%`} label="Brightness cap" max={1} min={0.1} onChange={(MusicSyncBrightness) => update({ MusicSyncBrightness })} onPreview={(MusicSyncBrightness) => preview({ MusicSyncBrightness })} step={0.05} value={settings.MusicSyncBrightness} />
        </Row>
      </Disclosure>
    </div>
  );
}
