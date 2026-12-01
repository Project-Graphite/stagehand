import { Badge, Banner, Button, ConfirmDialog, EmptyState, Icon, Note, OptionGrid, OptionTile, PageHeader, Progress, Row, SectionHeading, SegmentedControl, Switch, Tabs, Toggle, type IconName } from '../components/ui/index.ts';
import { useCallback, useEffect, useRef, useState } from 'react';
import { host, type CoolerScreen, type CoolerScreensaver, type FanGroup, type HostMethods, type ScreensState, type WallpaperItem } from '../bridge.ts';
import { Range } from '../components/Controls.tsx';
import { CoolerThemeEditor } from '../components/CoolerThemeEditor.tsx';
import { ScreenPicker, type Choice } from '../components/ScreenPicker.tsx';
import { ScreenPreview } from '../components/ScreenPreview.tsx';
import { Chooser } from '../components/WallpaperPicker.tsx';
import { LinkedBadge } from '../components/LightingLink.tsx';
import { fav } from '../favourites.ts';
import { templateLabel } from '../format.ts';
import { useStore } from '../store.tsx';

const converting = 'Waiting for L-Connect to convert the file. A video can take a minute or more.';
const fitting = 'Fitting it to the cooler screen. A long video can take a minute.';

type Act = (message: string, call: () => Promise<ScreensState | null>) => void;

function Working({ message }: { message: string }) {
  const [seconds, setSeconds] = useState(0);
  useEffect(() => {
    const timer = setInterval(() => setSeconds((value) => value + 1), 1000);
    return () => clearInterval(timer);
  }, []);
  return (
    <Banner title={`${message} ${seconds} s`} tone="info">
      <Progress label={message} />
    </Banner>
  );
}

function Rotation({ value, onCommit }: { value: number; onCommit: (rotation: number) => void }) {
  const [shown, setShown] = useState(value);
  const timer = useRef(0);
  useEffect(() => setShown(value), [value]);
  useEffect(() => () => clearTimeout(timer.current), []);
  return (
    <div aria-label="Rotation" className="flex gap-2" role="group">
      {[0, 1, 2, 3].map((turn) => (
        <OptionTile
          className="w-16 justify-items-center"
          key={turn}
          label={`${turn * 90}°`}
          onSelect={() => {
            setShown(turn);
            clearTimeout(timer.current);
            timer.current = window.setTimeout(() => onCommit(turn), 700);
          }}
          selected={shown === turn}
        >
          <span className="grid h-6 place-items-center text-muted" style={{ transform: `rotate(${turn * 90}deg)` }}>
            <Icon name="chevron-up" size={20} />
          </span>
        </OptionTile>
      ))}
    </div>
  );
}

function FanScreens({ group, act }: { group: FanGroup; act: Act }) {
  const [picking, setPicking] = useState<{ kind: 'fan' | 'startup'; pos: number } | null>(null);
  const targets: Choice[] = [...group.screens.map((screen) => ({ value: String(screen.pos), label: `Screen ${screen.pos}` })), { value: 'all', label: 'All screens' }];
  const ordered = picking ? [targets.find((choice) => choice.value === String(picking.pos))!, ...targets.filter((choice) => choice.value !== String(picking.pos))] : targets;
  const on = group.brightness > 0;

  return (
    <section className="grid gap-3">
      <SectionHeading
        action={<Switch checked={on} label={`${group.name} on`} onChange={(next) => act('', () => host.call('screens.fan.brightness', { hubId: group.hubId, level: next ? group.restoreLevel : 0 }))} />}
        description={`${group.screens.length} ${group.screens.length === 1 ? 'screen' : 'screens'}. Brightness and rotation apply to all of them.`}
        title={group.name}
      />
      <div className="panel p-4">
        <OptionGrid min="12rem">
          {group.screens.map((screen) => (
            <div className="grid gap-2.5" key={screen.pos}>
              <button
                aria-label={`Change the template on screen ${screen.pos}`}
                className={`group relative block cursor-pointer overflow-hidden rounded-(--radius-panel) border-0 bg-transparent p-0 transition-opacity ${on ? '' : 'opacity-50'}`}
                onClick={() => setPicking({ kind: 'fan', pos: screen.pos })}
                type="button"
              >
                <ScreenPreview label={`Screen ${screen.pos} now`} preview={screen.preview} ratio="1" />
                <span className="absolute inset-x-0 bottom-0 flex justify-center bg-linear-to-t from-paper/80 to-transparent pt-8 pb-2 text-small opacity-0 transition-opacity group-hover:opacity-100 group-focus-visible:opacity-100">Change template</span>
              </button>
              <div className="flex flex-wrap items-center justify-between gap-x-2 gap-y-1.5">
                <span className="text-small whitespace-nowrap">Screen {screen.pos}</span>
                <span className="flex gap-1">
                  <Button icon="image" onClick={() => setPicking({ kind: 'fan', pos: screen.pos })} size="small" variant="secondary">
                    Template
                  </Button>
                  <Button icon="upload" onClick={() => act(converting, () => host.call('screens.background', { hubId: group.hubId, pos: screen.pos }))} size="small" variant="secondary">
                    File
                  </Button>
                </span>
              </div>
            </div>
          ))}
        </OptionGrid>
      </div>
      <div className="panel-rows">
        <Row label="Brightness">
          <Range format={(value) => `${value}%`} label="Brightness" max={100} min={1} onChange={(level) => act('', () => host.call('screens.fan.brightness', { hubId: group.hubId, level }))} step={1} value={Math.max(1, group.brightness)} />
        </Row>
        <Row hint="Turns the picture on every screen. Playback restarts." label="Rotation">
          <Rotation onCommit={(rotation) => act('Rotating…', () => host.call('screens.fan.rotation', { hubId: group.hubId, rotation }))} value={group.rotation} />
        </Row>
        <Row hint="What the fans show before L-Connect takes over." label="Startup screen">
          <Button onClick={() => setPicking({ kind: 'startup', pos: group.screens[0]!.pos })} size="small" variant="secondary">
            Change
          </Button>
        </Row>
      </div>
      {picking && (
        <ScreenPicker
          current=""
          kind={picking.kind}
          onChoose={(item, target) => {
            const pos = target === 'all' || target === '' ? picking.pos : Number(target);
            const all = target === 'all';
            if (picking.kind === 'fan') act('Applying the template…', () => host.call('screens.fan.template', { hubId: group.hubId, pos, id: item.id, scope: item.scope, all }));
            else act('Saving the startup screen…', () => host.call('screens.fan.startup', { hubId: group.hubId, pos, id: item.id, all }));
          }}
          onClose={() => setPicking(null)}
          screens={group.screens.length}
          targets={group.screens.length > 1 ? ordered : undefined}
          title={picking.kind === 'fan' ? 'Choose a template' : 'Choose a startup screen'}
        />
      )}
    </section>
  );
}

const coolerLooks: { kind: '2d' | '3d' | 'theme'; title: string; list: 'cooler2d' | 'cooler3d' | 'theme'; icon: IconName }[] = [
  { kind: '2d', title: '2D template', list: 'cooler2d', icon: 'image' },
  { kind: '3d', title: '3D scene', list: 'cooler3d', icon: 'disc' },
  { kind: 'theme', title: 'Layout', list: 'theme', icon: 'sparkles' },
];

const saverModes: { value: CoolerScreensaver['mode']; label: string }[] = [
  { value: 'black', label: 'Black screen' },
  { value: 'animation', label: "L-Connect's animation" },
  { value: 'video', label: 'Your video' },
  { value: 'off', label: 'Off' },
];

const capitalised = (text: string) => text.charAt(0).toUpperCase() + text.slice(1);

function LookTile({ title, detail, icon, showing, onSelect }: { title: string; detail: string; icon: IconName; showing: boolean; onSelect: () => void }) {
  return (
    <button aria-pressed={showing} className="tile" onClick={onSelect} type="button">
      <span className="flex items-center justify-between text-muted">
        <Icon name={icon} size={20} />
        {showing && <Badge tone="accent">Showing</Badge>}
      </span>
      <span className="grid">
        <span className="text-small">{title}</span>
        <span className="truncate text-small text-muted">{detail}</span>
      </span>
    </button>
  );
}

function Cooler({ cooler, act }: { cooler: CoolerScreen; act: Act }) {
  const { settings, update } = useStore();
  const [picking, setPicking] = useState<(typeof coolerLooks)[number] | null>(null);
  const [editing, setEditing] = useState(false);
  const [wallpapers, setWallpapers] = useState<WallpaperItem[]>([]);
  const [choosingWallpaper, setChoosingWallpaper] = useState(false);
  const [previewOnly, setPreviewOnly] = useState<WallpaperItem | null>(null);
  const currentId = { '2d': cooler.template2d, '3d': cooler.template3d, theme: cooler.themeInfoId };
  const set = (patch: HostMethods['screens.cooler.set'][0]) => act('', () => host.call('screens.cooler.set', patch));
  const underTheme = cooler.look === 'theme';
  const chooseFile = (theme: boolean) => act(fitting, () => host.call('screens.cooler.background', { underTheme: theme }));
  const showWallpaper = (wallpaper: string, still: boolean) => act(fitting, () => host.call('screens.cooler.background', { underTheme, wallpaper, still }));
  const applyTheme = (onBackground: boolean) => act('Applying the layout…', () => host.call('screens.cooler.apply', { kind: 'theme', id: cooler.themeInfoId, onBackground }));
  const saver = cooler.screensaver;
  const setSaver = (patch: Partial<CoolerScreensaver>) => act('', () => host.call('screens.cooler.screensaver', { ...saver, ...patch }));
  const closeEditor = useCallback(() => setEditing(false), []);
  const closeWallpapers = useCallback(() => setChoosingWallpaper(false), []);

  useEffect(() => {
    host.call('wallpaper.list').then((list) => setWallpapers(list.available ? list.items : []));
  }, []);

  return (
    <section className="grid gap-3">
      <SectionHeading action={<Switch checked={cooler.on} label="Cooler screen on" onChange={(on) => set({ on })} />} description="HydroShift II OLED Curve" title="Cooler screen" />
      <div className={`panel p-4 transition-opacity ${cooler.on ? '' : 'opacity-50'}`}>
        <div className="mx-auto max-w-xl">
          <ScreenPreview label="Cooler screen now" overlay={cooler.overlay} preview={cooler.preview} ratio="2288 / 1080" />
        </div>
      </div>
      {cooler.split !== 0 ? (
        <p className="panel p-4 text-small text-muted">The screen is split into several areas. Change the layout in L-Connect to pick a look from here.</p>
      ) : (
        <>
          <OptionGrid min="12rem">
            {coolerLooks.map((look) => (
              <LookTile detail={templateLabel(currentId[look.kind])} icon={look.icon} key={look.kind} onSelect={() => setPicking(look)} showing={cooler.look === look.kind} title={look.title} />
            ))}
            <LookTile
              detail={cooler.background ? cooler.background.name : 'Picture, video or wallpaper'}
              icon="upload"
              onSelect={() => (cooler.background ? act('Applying…', () => host.call('screens.cooler.apply', { kind: 'background', id: '', onBackground: true })) : chooseFile(false))}
              showing={cooler.look === 'background'}
              title="Your background"
            />
          </OptionGrid>
          <div className="pt-3">
            <SectionHeading
              action={
                <Button icon="sliders" onClick={() => setEditing(true)} size="small" variant="secondary">
                  Customise
                </Button>
              }
              description="The clock, temperatures and other readings drawn over the picture."
              title="Layout"
            />
          </div>
          <div className="panel-rows">
            <Row hint={templateLabel(cooler.themeInfoId)} label="Layout">
              <Button onClick={() => setPicking(coolerLooks[2]!)} size="small" variant="secondary">
                Change
              </Button>
            </Row>
            <Row hint={cooler.background ? undefined : 'Choosing your background asks for a picture or video first.'} label="Behind the layout">
              <SegmentedControl
                label="Behind the layout"
                onChange={(behind) => (behind === 'yours' && !cooler.background ? chooseFile(true) : applyTheme(behind === 'yours'))}
                options={[
                  { value: 'own', label: "The layout's own" },
                  { value: 'yours', label: 'Your background' },
                ]}
                value={underTheme && cooler.themeOnBackground ? 'yours' : 'own'}
              />
            </Row>
            <Toggle
              checked={settings.CoolerLightingColours !== 'Off'}
              description="Recolours the layout whenever the lighting profile changes. The cooler redraws it, which can take a few seconds."
              favourite={fav.setting('CoolerLightingColours')}
              label="Match the active lighting"
              onChange={(on) => update({ CoolerLightingColours: on ? 'Accent' : 'Off' })}
            />
            {settings.CoolerLightingColours !== 'Off' && (
              <Row hint={<LinkedBadge />} label="Recolour">
                <SegmentedControl
                  label="Recolour"
                  onChange={(CoolerLightingColours) => update({ CoolerLightingColours })}
                  options={[
                    { value: 'Accent', label: 'Accent only' },
                    { value: 'All', label: 'Accent and text' },
                  ]}
                  value={settings.CoolerLightingColours}
                />
              </Row>
            )}
          </div>
          <div className="pt-3">
            <SectionHeading description="Cropped to fill the 2288 × 1080 screen. It shows on its own or behind the layout." title="Your background" />
          </div>
          <div className="panel-rows">
            <div className="panel-row flex flex-wrap items-center gap-4">
              {cooler.background && (
                <div className="w-36 shrink-0">
                  <ScreenPreview label="Your background" preview={cooler.background.preview} ratio="2288 / 1080" />
                </div>
              )}
              <div className="min-w-0 flex-1 basis-40">
                <p className="truncate text-body">{cooler.background ? cooler.background.name : 'None yet'}</p>
                <p className="text-small text-muted">{underTheme ? 'Goes behind the layout.' : 'Shows on its own.'}</p>
              </div>
              <Button icon="upload" onClick={() => chooseFile(underTheme)} size="small" variant="secondary">
                Picture or video
              </Button>
              {wallpapers.length > 0 && (
                <Button icon="image" onClick={() => setChoosingWallpaper(true)} size="small" variant="secondary">
                  Wallpaper Engine
                </Button>
              )}
            </div>
          </div>
        </>
      )}
      <div className="pt-3">
        <SectionHeading description={`Every ${saver.interval} minutes L-Connect swaps the picture for this to rest the OLED pixels, then switches back.`} title="Screen saver" />
      </div>
      <div className="panel-rows">
        <Row label="Show">
          <SegmentedControl label="Screen saver" onChange={(mode) => setSaver({ mode })} options={saverModes.filter((mode) => mode.value !== 'video' || saver.mode === 'video')} value={saver.mode} />
        </Row>
        {saver.mode === 'black' && (
          <Row hint="The screen also drops to zero brightness." label="Stay black for">
            <SegmentedControl
              label="Stay black for"
              onChange={(seconds) => setSaver({ seconds: Number(seconds) })}
              options={[
                { value: '30', label: '30 seconds' },
                { value: '60', label: '1 minute' },
                { value: '300', label: '5 minutes' },
              ]}
              value={String(saver.seconds)}
            />
          </Row>
        )}
        {saver.mode === 'off' ? (
          <Note>With no screen saver the same picture stays lit all the time, which can burn into an OLED screen.</Note>
        ) : (
          <Row label="Every">
            <SegmentedControl label="Every" onChange={(interval) => setSaver({ interval: Number(interval) })} options={[5, 10, 15, 30, 45, 60].map((minutes) => ({ value: String(minutes), label: `${minutes} min` }))} value={String(saver.interval)} />
          </Row>
        )}
      </div>
      <div className="panel-rows mt-3">
        <Row label="Brightness">
          <Range format={(value) => `${value}%`} label="Brightness" max={100} min={1} onChange={(brightness) => set({ brightness })} step={1} value={Math.max(1, cooler.brightness)} />
        </Row>
        <Row hint="Which way the pump tubes leave the cooler." label="Tubes">
          <SegmentedControl label="Tubes" onChange={(next) => set({ tubeOrientation: Number(next) })} options={[{ value: '0', label: 'Top' }, { value: '1', label: 'Bottom' }]} size="small" value={String(cooler.tubeOrientation)} />
        </Row>
        <Toggle checked={cooler.offlineClock} description="Shows the time while L-Connect isn't running." label="Clock when offline" onChange={(offlineClock) => set({ offlineClock })} />
      </div>
      {picking && (
        <ScreenPicker
          current={currentId[picking.kind]}
          kind={picking.list}
          onChoose={(item) => act(picking.kind === 'theme' ? 'Applying the layout…' : 'Applying…', () => host.call('screens.cooler.apply', { kind: picking.kind, id: item.id, onBackground: cooler.themeOnBackground }))}
          onClose={() => setPicking(null)}
          title={`Choose a ${picking.title.toLowerCase()}`}
          wide={picking.kind !== '3d'}
        />
      )}
      {editing && (
        <CoolerThemeEditor
          background={cooler.themeOnBackground ? (cooler.background?.preview ?? null) : null}
          id={cooler.themeInfoId}
          onClose={closeEditor}
          onSave={() => {
            setEditing(false);
            act('Applying the layout…', () => host.call('screens.cooler.theme.save', { id: cooler.themeInfoId, onBackground: cooler.themeOnBackground }));
          }}
          title={templateLabel(cooler.themeInfoId)}
        />
      )}
      {choosingWallpaper && (
        <Chooser
          list={wallpapers}
          note={(item) => (item.type === 'video' ? 'Video' : `${capitalised(item.type)} · ${item.preview ? 'preview only' : "can't be used"}`)}
          onChoose={(file) => {
            const item = wallpapers.find((candidate) => candidate.file === file)!;
            if (item.type === 'video') showWallpaper(file, false);
            else setPreviewOnly(item);
          }}
          onClose={closeWallpapers}
          value=""
        />
      )}
      {previewOnly &&
        (previewOnly.preview ? (
          <ConfirmDialog confirmLabel="Use the preview" onClose={() => setPreviewOnly(null)} onConfirm={() => showWallpaper(previewOnly.file, true)} title="Use its preview instead?">
            “{previewOnly.title}” is a {previewOnly.type} wallpaper. Wallpaper Engine draws those live, so there's no video file to copy to the cooler. Stagehand can use the wallpaper's preview instead: a small picture or short clip, so it looks soft on the big screen.
          </ConfirmDialog>
        ) : (
          <ConfirmDialog confirmLabel="OK" onClose={() => setPreviewOnly(null)} onConfirm={() => undefined} title="This wallpaper can't be used">
            “{previewOnly.title}” is a {previewOnly.type} wallpaper with no preview, and Wallpaper Engine draws it live, so there's nothing Stagehand can copy to the cooler.
          </ConfirmDialog>
        ))}
    </section>
  );
}

export function CaseScreens() {
  const { caseState, setCaseState } = useStore();
  const [state, setState] = useState<ScreensState | null>(null);
  const [problem, setProblem] = useState('');
  const [notice, setNotice] = useState('');
  const [working, setWorking] = useState('');
  const [tab, setTab] = useState<'fans' | 'cooler'>('fans');
  const busy = useRef(false);

  const load = useCallback(() => {
    if (busy.current) return;
    host.call('screens.get').then(
      (next) => {
        setState(next);
        setProblem('');
      },
      (failure: Error) => setProblem(failure.message),
    );
  }, []);

  useEffect(() => {
    load();
    window.addEventListener('focus', load);
    return () => window.removeEventListener('focus', load);
  }, [load]);

  const act: Act = (message, call) => {
    if (busy.current) return;
    busy.current = true;
    setNotice('');
    setWorking(message);
    call()
      .then((next) => next && setState(next))
      .catch((failure: Error) => setNotice(failure.message))
      .finally(() => {
        busy.current = false;
        setWorking('');
      });
  };

  if (!state) {
    return (
      <div className="grid gap-6">
        <PageHeader title="Fans and cooler" />
        {problem ? (
          <EmptyState icon="panel" title="L-Connect 3 isn't running">
            Stagehand changes the fan and cooler screens through Lian Li L-Connect 3. Start it, then reopen this page.
          </EmptyState>
        ) : (
          <p className="text-small text-muted">Asking L-Connect…</p>
        )}
      </div>
    );
  }

  if (state.fans.length === 0 && !state.cooler) {
    return (
      <div className="grid gap-6">
        <PageHeader title="Fans and cooler" />
        <EmptyState icon="panel" title="No fan or cooler screens found">
          L-Connect 3 doesn't list any LCD fans or a HydroShift II OLED Curve cooler. Stagehand shows them here once it does.
        </EmptyState>
      </div>
    );
  }

  const both = state.fans.length > 0 && !!state.cooler;
  const section = both ? tab : state.cooler ? 'cooler' : 'fans';

  return (
    <div className="grid gap-6">
      <PageHeader title="Fans and cooler">The LCD fan screens and the cooler screen, through L-Connect 3.</PageHeader>
      {both && (
        <Tabs
          label="Screens"
          onChange={setTab}
          tabs={[
            { value: 'fans', label: 'Fans' },
            { value: 'cooler', label: 'Cooler' },
          ]}
          value={tab}
        />
      )}
      {caseState.screensOff && (
        <Banner
          action={
            <Button onClick={async () => setCaseState(await host.call('case.setScreens', { on: true }))} size="small" variant="secondary">
              Turn screens on
            </Button>
          }
          tone="info"
        >
          The Screens switch is off, so these screens may be dark.
        </Banner>
      )}
      {working && <Working message={working} />}
      {notice && <Banner title={notice} tone="danger" />}
      {section === 'fans' && state.fans.map((group) => <FanScreens act={act} group={group} key={group.hubId} />)}
      {section === 'cooler' && state.cooler && <Cooler act={act} cooler={state.cooler} />}
    </div>
  );
}
