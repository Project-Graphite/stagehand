import '../../../shared/components/lighting.css';
import { useEffect, useState, type ReactNode } from 'react';
import { host, type AutomationRule, type CoolerScreen, type LightingProfile, type LightingTheme, type ScreenTemplate, type Settings, type WallpaperList } from '../../../shared/bridge/bridge.ts';
import { parseFavourite, settingDefs, sleepChoices, type CoolerKind, type SettingDef, type SettingKey } from '../../../shared/utils/favourites.ts';
import { templateLabel } from '../../../shared/utils/format.ts';
import { useLive, useSleep, useStore } from '../../../shared/store/store.tsx';
import { Range } from '../../../shared/components/Controls.tsx';
import { SceneThumb } from '../../../shared/components/SceneCanvas.tsx';
import { ThemePreview, useApplyTheme, useThemeTemplates } from '../../../shared/components/Themes.tsx';
import { ProfilePreview } from '../../../shared/components/ProfileCards.tsx';
import { Badge, Icon, IconButton, SectionHeading, SegmentedControl, Select, SortableList, Switch, type IconName } from '../../../shared/components/ui/index.ts';

interface Handle {
  id: string;
  grip: ReactNode;
  remove: () => void;
}

function useSource<T>(needed: boolean, load: () => Promise<T>) {
  const [value, setValue] = useState<T | null>();
  useEffect(() => {
    if (needed) load().then(setValue, () => setValue(null));
  }, [needed]);
  return [value, setValue] as const;
}

function useAction() {
  const [state, setState] = useState({ busy: false, error: '' });
  const run = async (action: () => Promise<unknown>) => {
    setState({ busy: true, error: '' });
    try {
      await action();
      setState({ busy: false, error: '' });
    } catch (failure) {
      setState({ busy: false, error: (failure as Error).message });
    }
  };
  return [run, state] as const;
}

function Card({ handle, icon, title, active = false, children }: { handle: Handle; icon: IconName; title: string; active?: boolean; children: ReactNode }) {
  return (
    <div className="profile-card" data-active={active} data-fav={handle.id}>
      <div className="flex items-center gap-1.5">
        <Icon className="shrink-0 text-muted" name={icon} size={16} />
        <span className="min-w-0 flex-1 truncate text-small">{title}</span>
        {handle.grip}
        <IconButton icon="x" label={`Remove ${title} from favourites`} onClick={handle.remove} size="small" />
      </div>
      {children}
    </div>
  );
}

function SwitchBody({ checked, label, onChange, disabled }: { checked: boolean; label: string; onChange: (checked: boolean) => void; disabled?: boolean }) {
  return (
    <div className="flex items-center justify-between gap-3">
      <span className="text-small text-muted">{checked ? 'On' : 'Off'}</span>
      <Switch checked={checked} disabled={disabled} label={label} onChange={onChange} />
    </div>
  );
}

function ApplyBody({ onApply, preview, caption, active, busy, error, disabled }: { onApply: () => void; preview: ReactNode; caption: string; active: boolean; busy: boolean; error: string; disabled?: boolean }) {
  return (
    <>
      <button aria-label={caption} aria-pressed={active} className="grid gap-2 bg-transparent p-0 text-left disabled:opacity-55" disabled={disabled || busy} onClick={onApply} type="button">
        {preview}
        <span className="flex items-center gap-2 text-small text-muted">
          {busy ? 'Applying…' : active ? <Badge tone="accent">Active</Badge> : caption}
        </span>
      </button>
      {error && <p className="text-micro text-danger">{error}</p>}
    </>
  );
}

const placeholder = (icon: IconName) => (
  <span className="grid h-14 place-items-center rounded-(--radius-mark) bg-paper text-muted">
    <Icon name={icon} size={22} />
  </span>
);

const thumbnail = (url: string | null, aspect: string) => (
  <span className="grid overflow-hidden rounded-(--radius-mark) bg-paper" style={{ aspectRatio: aspect }}>
    {url && <img alt="" className="size-full object-cover" decoding="async" loading="lazy" src={url} />}
  </span>
);

function SettingCard({ handle, name }: { handle: Handle; name: SettingKey }) {
  const { settings, app, update } = useStore();
  const def: SettingDef = settingDefs[name];
  const current = settings[name as keyof Settings];
  const write = (value: unknown) => update({ [name]: value } as Partial<Settings>);
  return (
    <Card handle={handle} icon={def.icon} title={def.label}>
      {def.control === 'toggle' && <SwitchBody checked={Boolean(current)} label={def.label} onChange={write} />}
      {def.control === 'range' && <Range className="w-full" format={def.format} label={def.label} max={def.max} min={def.min} onChange={write} step={def.step} value={def.read ? def.read(settings, app) : (current as number)} />}
      {def.control === 'choice' && (
        <div className="[&_.seg]:flex [&_.seg]:w-full [&_.seg>button]:flex-1 [&_.seg>button]:px-2">
          <SegmentedControl<string>
            label={def.label}
            onChange={(value) => write(def.options.find((option) => String(option.value) === value)!.value)}
            options={def.options.map((option) => ({ value: String(option.value), label: option.label }))}
            value={String(current)}
          />
        </div>
      )}
      {def.control === 'scene' && <Select aria-label={def.label} onChange={write} options={settings.Scenes.map((scene) => ({ value: scene.Id, label: scene.Name }))} size="small" value={current as string} />}
    </Card>
  );
}

function CaseCard({ handle, part }: { handle: Handle; part: 'lights' | 'screens' }) {
  const { caseState, setCaseState } = useLive();
  const [run] = useAction();
  const lights = part === 'lights';
  return (
    <Card handle={handle} icon={lights ? 'sparkles' : 'panel'} title={lights ? 'RGB lighting' : 'Screens'}>
      <SwitchBody
        checked={lights ? !caseState.lightsOff : !caseState.screensOff}
        label={lights ? 'RGB lighting' : 'Screens'}
        onChange={(on) => run(async () => setCaseState(await host.call(lights ? 'case.setLights' : 'case.setScreens', { on })))}
      />
    </Card>
  );
}

function SceneCard({ handle, id }: { handle: Handle; id: string }) {
  const { settings, setSettings } = useStore();
  const [run, state] = useAction();
  const scene = settings.Scenes.find((candidate) => candidate.Id === id)!;
  return (
    <Card active={settings.SceneOverride === id} handle={handle} icon="monitor" title={scene.Name}>
      <ApplyBody active={settings.SceneOverride === id} busy={state.busy} caption="Show on the case screen" error={state.error} onApply={() => run(async () => setSettings(await host.call('scene.apply', { id })))} preview={<SceneThumb scene={scene} />} />
    </Card>
  );
}

function ProfileCard({ handle, profile }: { handle: Handle; profile: LightingProfile }) {
  const { lighting, setLighting } = useLive();
  const [run, state] = useAction();
  const active = profile.Id === lighting?.activeProfile;
  return (
    <Card active={active} handle={handle} icon="sparkles" title={profile.Name}>
      <ApplyBody active={active} busy={state.busy} caption="Apply lighting profile" disabled={!lighting?.available} error={state.error} onApply={() => run(async () => setLighting(await host.call('lighting.profile.apply', { id: profile.Id })))} preview={<ProfilePreview profile={profile} />} />
    </Card>
  );
}

function ThemeCard({ handle, theme, apply, error }: { handle: Handle; theme: LightingTheme; apply: (theme: LightingTheme) => void; error: string }) {
  const { lighting } = useLive();
  const templates = useThemeTemplates([theme]);
  const active = theme.Id === lighting?.activeTheme;
  return (
    <Card active={active} handle={handle} icon="sparkles" title={theme.Name}>
      <ApplyBody active={active} busy={false} caption="Apply theme" disabled={!lighting?.available} error={error} onApply={() => apply(theme)} preview={<ThemePreview templates={templates} theme={theme} />} />
    </Card>
  );
}

function RuleCard({ handle, rule, change }: { handle: Handle; rule: AutomationRule; change: (rules: AutomationRule[]) => void }) {
  const [run, state] = useAction();
  return (
    <Card handle={handle} icon="repeat" title={rule.Name}>
      <SwitchBody checked={rule.Enabled} label={`${rule.Name} on`} onChange={(Enabled) => run(async () => change(await host.call('rules.save', { rule: { ...rule, Enabled } })))} />
      {state.error && <p className="text-micro text-danger">{state.error}</p>}
    </Card>
  );
}

function SleepCard({ handle, minutes, label }: { handle: Handle; minutes: number; label: string }) {
  const [sleep, setSleep] = useSleep();
  const [run, state] = useAction();
  return (
    <Card handle={handle} icon="clock" title={`Sleep timer, ${label}`}>
      <ApplyBody active={false} busy={state.busy} caption={sleep.until ? 'Restart with this time' : 'Start the sleep timer'} error={state.error} onApply={() => run(async () => setSleep(await host.call('sleep.start', { minutes })))} preview={placeholder('clock')} />
    </Card>
  );
}

function WallpaperCard({ handle, item }: { handle: Handle; item: WallpaperList['items'][number] }) {
  const { settings, update } = useStore();
  const active = settings.Backdrop.Background === 'Wallpaper' && settings.Backdrop.WallpaperFile === item.file;
  return (
    <Card active={active} handle={handle} icon="image" title={item.title}>
      <ApplyBody active={active} busy={false} caption="Use as the background" error="" onApply={() => update({ Backdrop: { ...settings.Backdrop, Background: 'Wallpaper', WallpaperFile: item.file } })} preview={thumbnail(item.preview, '16 / 9')} />
    </Card>
  );
}

function ScreenTemplateCard({ handle, template, aspect, active, caption, apply }: { handle: Handle; template: ScreenTemplate; aspect: string; active: boolean; caption: string; apply: () => Promise<unknown> }) {
  const [run, state] = useAction();
  return (
    <Card active={active} handle={handle} icon="panel" title={templateLabel(template.id)}>
      <ApplyBody active={active} busy={state.busy} caption={caption} error={state.error} onApply={() => run(apply)} preview={thumbnail(template.preview, aspect)} />
    </Card>
  );
}

function coolerActive(cooler: CoolerScreen, kind: CoolerKind, id: string) {
  const current = { '2d': cooler.template2d, '3d': cooler.template3d, theme: cooler.themeInfoId }[kind];
  return cooler.look === kind && current === id;
}

export function Favourites() {
  const { settings, update, app } = useStore();
  const { caseState, lighting } = useLive();
  const ids = settings.Favourites;
  const kinds = new Set(ids.map((id) => parseFavourite(id).kind));
  const coolerKinds = new Set(ids.filter((id) => id.startsWith('cooler:')).map((id) => parseFavourite(parseFavourite(id).rest).kind));
  const theme = useApplyTheme();
  const [rules, setRules] = useSource(kinds.has('rule'), () => host.call('rules.get'));
  const [wallpapers] = useSource(kinds.has('wallpaper'), () => host.call('wallpaper.list'));
  const [screens, setScreens] = useSource(kinds.has('fan') || kinds.has('cooler'), () => host.call('screens.get'));
  const [fanTemplates] = useSource(kinds.has('fan'), () => host.call('screens.templates', { kind: 'fan' }));
  const [templates2d] = useSource(coolerKinds.has('2d'), () => host.call('screens.templates', { kind: 'cooler2d' }));
  const [templates3d] = useSource(coolerKinds.has('3d'), () => host.call('screens.templates', { kind: 'cooler3d' }));
  const [templatesTheme] = useSource(coolerKinds.has('theme'), () => host.call('screens.templates', { kind: 'theme' }));
  const coolerTemplates = { '2d': templates2d, '3d': templates3d, theme: templatesTheme };

  const resolve = (id: string, handle: Handle): ReactNode | 'gone' | null => {
    const { kind, rest } = parseFavourite(id);
    switch (kind) {
      case 'setting': {
        const def: SettingDef | undefined = (settingDefs as Record<string, SettingDef>)[rest];
        if (!def) return 'gone';
        return def.available && !def.available(app) ? null : <SettingCard handle={handle} name={rest as SettingKey} />;
      }
      case 'case':
        if (rest !== 'lights' && rest !== 'screens') return 'gone';
        return caseState.available ? <CaseCard handle={handle} part={rest} /> : null;
      case 'scene':
        return settings.Scenes.some((scene) => scene.Id === rest) ? <SceneCard handle={handle} id={rest} /> : 'gone';
      case 'profile': {
        if (!lighting) return null;
        const profile = lighting.profiles.find((candidate) => candidate.Id === rest);
        return profile ? <ProfileCard handle={handle} profile={profile} /> : 'gone';
      }
      case 'theme': {
        if (!lighting) return null;
        const found = lighting.themes.find((candidate) => candidate.Id === rest);
        return found ? <ThemeCard apply={theme.apply} error={theme.error} handle={handle} theme={found} /> : 'gone';
      }
      case 'rule': {
        if (!rules) return null;
        const rule = rules.find((candidate) => candidate.Id === rest);
        return rule ? <RuleCard change={setRules} handle={handle} rule={rule} /> : 'gone';
      }
      case 'sleep': {
        const choice = sleepChoices.find(([minutes]) => String(minutes) === rest);
        return choice ? <SleepCard handle={handle} label={choice[1]} minutes={choice[0]} /> : 'gone';
      }
      case 'wallpaper': {
        if (!wallpapers?.available) return null;
        const item = wallpapers.items.find((candidate) => candidate.file === rest);
        return item ? <WallpaperCard handle={handle} item={item} /> : 'gone';
      }
      case 'fan': {
        const { kind: scope, rest: templateId } = parseFavourite(rest);
        const hub = screens?.fans[0];
        if (!hub || !fanTemplates) return null;
        const template = fanTemplates.find((candidate) => candidate.id === templateId && String(candidate.scope) === scope);
        if (!template) return 'gone';
        return (
          <ScreenTemplateCard
            active={false}
            apply={async () => setScreens(await host.call('screens.fan.template', { hubId: hub.hubId, pos: hub.screens[0]!.pos, id: template.id, scope: template.scope, all: true }))}
            aspect={template.scope > 0 ? '4 / 3' : '1'}
            caption="Show on every fan screen"
            handle={handle}
            template={template}
          />
        );
      }
      case 'cooler': {
        const { kind: coolerKind, rest: templateId } = parseFavourite(rest);
        const list = coolerTemplates[coolerKind as CoolerKind];
        const cooler = screens?.cooler;
        if (!cooler || !list) return null;
        const template = list.find((candidate) => candidate.id === templateId);
        if (!template) return 'gone';
        return (
          <ScreenTemplateCard
            active={coolerActive(cooler, coolerKind as CoolerKind, templateId)}
            apply={async () => setScreens(await host.call('screens.cooler.apply', { kind: coolerKind as CoolerKind, id: templateId }))}
            aspect="2288 / 1080"
            caption="Show on the cooler screen"
            handle={handle}
            template={template}
          />
        );
      }
      default:
        return 'gone';
    }
  };

  const remove = (id: string) => update({ Favourites: ids.filter((candidate) => candidate !== id) });
  const noop: Handle = { id: '', grip: null, remove: () => undefined };
  const states = ids.map((id) => resolve(id, noop));
  const gone = ids.filter((_, index) => states[index] === 'gone');
  const visible = ids.filter((_, index) => states[index] !== 'gone' && states[index] !== null);
  const goneKey = gone.join('\n');

  useEffect(() => {
    if (gone.length) update({ Favourites: ids.filter((id) => !gone.includes(id)) });
  }, [goneKey]);

  return (
    <section className="grid content-start gap-2.5">
      <SectionHeading description="Right-click anything and choose Add to favourites. Drag to reorder." title="Favourites" />
      {visible.length === 0 ? (
        <div className="flex items-center gap-3 rounded-(--radius-card) border border-dashed border-line px-4 py-4 text-small text-muted">
          <Icon className="shrink-0" name="star" size={18} />
          <p>Nothing here yet. Right-click a setting, scene, lighting profile or theme and choose Add to favourites, or focus it and press Shift+F10.</p>
        </div>
      ) : (
        <SortableList
          className="grid grid-cols-[repeat(auto-fill,minmax(15rem,1fr))] items-start gap-2.5"
          getKey={(id) => id}
          items={visible}
          label="Favourites"
          onReorder={(next) => update({ Favourites: [...next, ...ids.filter((id) => !next.includes(id))] })}
          renderItem={(id, { grip }) => resolve(id, { id, grip, remove: () => remove(id) })}
        />
      )}
      {theme.feedback}
    </section>
  );
}

