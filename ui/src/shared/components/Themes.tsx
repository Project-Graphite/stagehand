import './lighting.css';
import { useEffect, useState, type ReactNode } from 'react';
import { host, type FanGroup, type LightingTheme, type ScreenTemplate, type TemplateKind, type ThemeCooler, type ThemeFan } from '../bridge/bridge.ts';
import { fav } from '../utils/favourites.ts';
import { templateLabel } from '../utils/format.ts';
import { useLive, useStore } from '../store/store.tsx';
import { KeyboardLookFields, KeyboardLookTile, keyboardSummary, MicLookFields, MicLookTile, micSummary, newKeyboardLook, newMicLook } from './DeviceLooks.tsx';
import { ProfilePreview } from './ProfileCards.tsx';
import { SceneThumb } from './SceneCanvas.tsx';
import { ScreenPicker, type Choice } from './ScreenPicker.tsx';
import { Badge, Banner, Button, ConfirmDialog, Dialog, Icon, IconButton, Menu, OptionGrid, OptionTile, Progress, SectionHeading, SegmentedControl, Select, Switch, TextField, type IconName } from './ui/index.ts';

type Templates = Partial<Record<TemplateKind, ScreenTemplate[]>>;

const hatch = 'repeating-linear-gradient(135deg, var(--color-line) 0 6px, var(--color-line-soft) 6px 12px)';
const coolerLists: Record<ThemeCooler['Look'], TemplateKind> = { '2d': 'cooler2d', '3d': 'cooler3d', theme: 'theme' };
const coolerNames: Record<ThemeCooler['Look'], string> = { '2d': '2D template', '3d': '3D scene', theme: 'Layout' };
const blankTheme: LightingTheme = { Id: '', Name: '', Profile: '', ChangesCaseScreen: true, Screen: 'Stagehand', Template: '', Scene: null, Cooler: null, Fans: [], Keyboard: null, Mic: null };

export function useThemeTemplates(themes: LightingTheme[]) {
  const [lists, setLists] = useState<Templates>({});
  const key = [...new Set(themes.flatMap((theme) => [...(theme.Cooler ? [coolerLists[theme.Cooler.Look]] : []), ...(theme.Fans.length > 0 ? ['fan' as const] : [])]))].sort().join(',');
  useEffect(() => {
    if (!key) return;
    for (const kind of key.split(',') as TemplateKind[]) host.call('screens.templates', { kind }).then((list) => setLists((current) => ({ ...current, [kind]: list })), () => undefined);
  }, [key]);
  return lists;
}

export function useApplyTheme() {
  const { settings, setSettings } = useStore();
  const { lighting, setLighting, reloadLighting } = useLive();
  const [pending, setPending] = useState<LightingTheme | null>(null);
  const [step, setStep] = useState('');
  const [error, setError] = useState('');
  const run = async (theme: LightingTheme) => {
    setError('');
    setStep('Applying the theme…');
    const stop = host.on('themeStep', setStep);
    try {
      if (theme.ChangesCaseScreen && theme.Screen === 'Stagehand' && theme.Scene !== null && (theme.Scene === '' || settings.Scenes.some((scene) => scene.Id === theme.Scene))) setSettings(await host.call('scene.apply', { id: theme.Scene }));
      setLighting(await host.call('lighting.theme.apply', { id: theme.Id }));
      reloadLighting();
    } catch (failure) {
      setError((failure as Error).message);
    } finally {
      stop();
      setStep('');
    }
  };
  const apply = (theme: LightingTheme) => (lighting?.screen && theme.ChangesCaseScreen && lighting.screen.mode !== theme.Screen ? setPending(theme) : void run(theme));
  const feedback = (
    <>
      {step && (
        <Banner title={step} tone="info">
          <Progress label={step} />
        </Banner>
      )}
      {pending && (
        <ConfirmDialog confirmLabel="Switch and apply" onClose={() => setPending(null)} onConfirm={() => void run(pending)} title={`Apply ${pending.Name}?`}>
          <p>This switches the 9.2″ screen to {pending.Screen === 'L-Connect' ? 'L-Connect' : 'Stagehand'} mode. Every monitor will blink once while Windows rearranges the displays.</p>
        </ConfirmDialog>
      )}
    </>
  );
  return { apply, feedback, error, busy: step !== '' };
}

function Placeholder({ icon, label, ratio }: { icon: IconName; label: string; ratio: string }) {
  return (
    <span className="grid place-items-center gap-0.5 rounded-(--radius-mark) bg-surface text-micro text-muted" style={{ aspectRatio: ratio }}>
      <Icon name={icon} size={14} />
      {label}
    </span>
  );
}

function CoolerThumb({ cooler, templates }: { cooler: ThemeCooler; templates: Templates }) {
  const preview = templates[coolerLists[cooler.Look]]?.find((template) => template.id === cooler.Template)?.preview;
  if (!preview) return <Placeholder icon="panel" label={coolerNames[cooler.Look]} ratio="2288 / 1080" />;
  return (
    <span className="grid overflow-hidden rounded-(--radius-mark) bg-surface" style={{ aspectRatio: '2288 / 1080' }}>
      <img alt="" className="size-full object-cover" decoding="async" loading="lazy" src={preview} />
    </span>
  );
}

function FanThumb({ fan, templates }: { fan: ThemeFan; templates: Templates }) {
  const preview = templates.fan?.find((template) => template.id === fan.Template && template.scope === fan.Scope)?.preview;
  return (
    <span className="grid w-7 shrink-0 overflow-hidden rounded-(--radius-mark) bg-surface" style={{ aspectRatio: fan.Scope > 0 ? '4 / 3' : '1' }} title={templateLabel(fan.Template)}>
      {preview && <img alt="" className="size-full object-cover" decoding="async" loading="lazy" src={preview} />}
    </span>
  );
}

function CaseThumb({ theme }: { theme: LightingTheme }) {
  const { settings } = useStore();
  if (theme.Screen === 'L-Connect') return <Placeholder icon="panel" label="L-Connect" ratio="1920 / 464" />;
  const scene = settings.Scenes.find((candidate) => candidate.Id === (theme.Scene === '' ? settings.SceneMusic : theme.Scene));
  if (!scene) return <Placeholder icon="monitor" label="Stagehand" ratio="1920 / 464" />;
  return (
    <span className="relative block">
      <SceneThumb scene={scene} />
      {theme.Scene === '' && <span className="absolute top-1 left-1 rounded-full bg-paper/80 px-1.5 text-micro text-muted">Automatic</span>}
    </span>
  );
}

export function ThemePreview({ theme, templates }: { theme: LightingTheme; templates: Templates }) {
  const { lighting } = useLive();
  const profile = lighting?.profiles.find((candidate) => candidate.Id === theme.Profile);
  const side = theme.Cooler !== null || theme.Fans.length > 0;
  return (
    <div aria-hidden="true" className="grid gap-1.5 rounded-field bg-paper p-1.5">
      {profile ? <ProfilePreview profile={profile} size="thin" /> : <div className="fx" data-size="thin" style={{ background: hatch }} />}
      {(theme.ChangesCaseScreen || side) && (
        <div className="flex items-start gap-1.5">
          {theme.ChangesCaseScreen && (
            <div className="min-w-0 flex-[3]">
              <CaseThumb theme={theme} />
            </div>
          )}
          {side && (
            <div className={`grid min-w-0 gap-1.5 ${theme.ChangesCaseScreen ? 'flex-[2]' : 'flex-1'}`}>
              {theme.Cooler && <CoolerThumb cooler={theme.Cooler} templates={templates} />}
              {theme.Fans.length > 0 && (
                <span className="flex flex-wrap gap-1">
                  {theme.Fans.map((fan) => (
                    <FanThumb fan={fan} key={`${fan.Hub}${fan.Pos}${fan.All}`} templates={templates} />
                  ))}
                </span>
              )}
            </div>
          )}
        </div>
      )}
      {(theme.Keyboard || theme.Mic) && (
        <div className="grid grid-cols-2 gap-1.5">
          {theme.Keyboard && <KeyboardLookTile look={theme.Keyboard} />}
          {theme.Mic && <MicLookTile look={theme.Mic} />}
        </div>
      )}
    </div>
  );
}

function useSummary() {
  const { settings } = useStore();
  const { lighting } = useLive();
  return (theme: LightingTheme) =>
    [
      lighting?.profiles.find((profile) => profile.Id === theme.Profile)?.Name ?? 'Lighting as it is',
      theme.ChangesCaseScreen && (theme.Screen === 'L-Connect' ? 'L-Connect screen' : theme.Scene === '' ? 'Automatic scene' : (settings.Scenes.find((scene) => scene.Id === theme.Scene)?.Name ?? 'Stagehand')),
      theme.Cooler && 'Cooler',
      theme.Keyboard && keyboardSummary(theme.Keyboard),
      theme.Mic && micSummary(theme.Mic),
      theme.Fans.length > 0 && `${theme.Fans.some((fan) => fan.All || fan.Scope > 0) ? 'All' : theme.Fans.length} fan${theme.Fans.length === 1 && !theme.Fans[0]!.All && theme.Fans[0]!.Scope === 0 ? '' : 's'}`,
    ]
      .filter(Boolean)
      .join(' · ');
}

function Part({ title, description, included, onInclude, children }: { title: string; description: string; included: boolean; onInclude: (included: boolean) => void; children: ReactNode }) {
  return (
    <section className={`panel overflow-hidden transition-opacity ${included ? '' : 'opacity-75'}`}>
      <div className="flex items-center justify-between gap-4 px-4 py-3">
        <div className="min-w-0">
          <h3 className="text-body">{title}</h3>
          <p className="text-small text-muted">{included ? description : 'Left as it is.'}</p>
        </div>
        <Switch checked={included} label={`Include the ${title.toLowerCase()}`} onChange={onInclude} />
      </div>
      {included && <div className="grid gap-3 border-t border-line-soft p-4">{children}</div>}
    </section>
  );
}

function ThemeDialog({ theme, onClose }: { theme: LightingTheme; onClose: () => void }) {
  const { settings, app } = useStore();
  const { lighting, setLighting, caseState } = useLive();
  const [draft, setDraft] = useState(theme);
  const [error, setError] = useState('');
  const [snapping, setSnapping] = useState(false);
  const [picking, setPicking] = useState<{ kind: TemplateKind; group?: FanGroup } | null>(null);
  const [fanGroups, setFanGroups] = useState<FanGroup[] | null>(null);
  const templates = useThemeTemplates([draft]);
  const summary = useSummary();
  useEffect(() => {
    if (caseState.available) host.call('screens.get').then((screens) => setFanGroups(screens.fans), () => setFanGroups([]));
  }, [caseState.available]);
  if (!lighting) return null;
  const set = (patch: Partial<LightingTheme>) => setDraft((current) => ({ ...current, ...patch }));
  const screenTemplates = lighting.screen?.templates;

  const snapshot = async () => {
    setSnapping(true);
    setError('');
    try {
      const current = await host.call('lighting.theme.snapshot');
      setDraft((existing) => ({ ...current, Id: existing.Id, Name: existing.Name, Fans: existing.Fans, Scene: current.Screen === 'Stagehand' ? current.Scene : null }));
    } catch (failure) {
      setError((failure as Error).message);
    } finally {
      setSnapping(false);
    }
  };

  const useCurrentCooler = async () => {
    setError('');
    try {
      const current = await host.call('lighting.theme.snapshot');
      if (current.Cooler) set({ Cooler: current.Cooler });
      else setError('The cooler screen is split into areas in L-Connect, so there is no single look to save.');
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  const chooseFan = (group: FanGroup, item: ScreenTemplate, target: string) => {
    const whole = item.scope > 0 || target === 'all';
    const others = draft.Fans.filter((fan) => fan.Hub !== group.hubId || (!whole && !fan.All && fan.Scope === 0 && String(fan.Pos) !== target));
    set({ Fans: [...others, { Hub: group.hubId, Pos: whole ? group.screens[0]!.pos : Number(target), Template: item.id, Scope: item.scope, All: target === 'all' }] });
  };

  const save = async () => {
    try {
      setLighting(await host.call('lighting.theme.save', { theme: draft }));
      onClose();
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  const scenes = settings.Scenes;
  const cooler = draft.Cooler;

  return (
    <Dialog
      footer={
        <>
          <Button onClick={onClose}>Cancel</Button>
          <Button disabled={!draft.Name.trim()} onClick={save} variant="primary">
            Save
          </Button>
        </>
      }
      onClose={onClose}
      title={theme.Id ? 'Edit theme' : 'New theme'}
      width="48rem"
    >
      <div className="grid gap-4">
        <div className="flex flex-wrap items-end gap-3">
          <div className="min-w-0 flex-1 basis-56">
            <TextField autoFocus label="Name" onChange={(event) => set({ Name: event.target.value })} value={draft.Name} />
          </div>
          <Button disabled={snapping || !lighting.available} icon="copy" onClick={snapshot} variant="secondary">
            {snapping ? 'Reading…' : 'Snapshot current setup'}
          </Button>
        </div>
        <div className="grid gap-1.5">
          <ThemePreview templates={templates} theme={draft} />
          <p className="text-small text-muted">{summary(draft)}</p>
        </div>
        {error && <Banner title={error} tone="danger" />}

        <Part description="Applied with the theme." included={draft.Profile !== ''} onInclude={(included) => set({ Profile: included ? lighting.activeProfile || (lighting.profiles[0]?.Id ?? '') : '' })} title="Lighting profile">
          {lighting.profiles.length === 0 ? (
            <p className="text-small text-muted">Create a lighting profile on the Lights page first.</p>
          ) : (
            <OptionGrid min="11rem">
              {lighting.profiles.map((profile) => (
                <OptionTile key={profile.Id} label={profile.Name} onSelect={() => set({ Profile: profile.Id })} selected={draft.Profile === profile.Id}>
                  <ProfilePreview profile={profile} />
                </OptionTile>
              ))}
            </OptionGrid>
          )}
        </Part>

        <Part description="What the 9.2″ screen shows." included={draft.ChangesCaseScreen} onInclude={(ChangesCaseScreen) => set({ ChangesCaseScreen })} title="Case screen">
          <SegmentedControl
            label="Case screen mode"
            onChange={(Screen) => set({ Screen })}
            options={[
              { value: 'Stagehand', label: 'Stagehand scene' },
              { value: 'L-Connect', label: 'L-Connect template' },
            ]}
            value={draft.Screen}
          />
          {draft.Screen === 'Stagehand' ? (
            <OptionGrid min="10rem">
              <OptionTile label="As it is" onSelect={() => set({ Scene: null })} selected={draft.Scene === null}>
                <Placeholder icon="monitor" label="Unchanged" ratio="1920 / 464" />
              </OptionTile>
              <OptionTile label="Automatic" onSelect={() => set({ Scene: '' })} selected={draft.Scene === ''}>
                <Placeholder icon="repeat" label="Music and idle" ratio="1920 / 464" />
              </OptionTile>
              {scenes.map((scene) => (
                <OptionTile key={scene.Id} label={scene.Name} onSelect={() => set({ Scene: scene.Id })} selected={draft.Scene === scene.Id}>
                  <SceneThumb scene={scene} />
                </OptionTile>
              ))}
            </OptionGrid>
          ) : screenTemplates ? (
            <Select
              label="L-Connect template"
              onChange={(Template) => set({ Template: Template === 'keep' ? '' : Template })}
              options={[{ value: 'keep', label: 'Whatever L-Connect last showed' }, ...screenTemplates.map((template) => ({ value: template.id, label: `${template.id}${template.landscape ? '' : ' (portrait)'}` }))]}
              size="small"
              value={draft.Template || 'keep'}
            />
          ) : (
            <p className="text-small text-muted">The screen shows whatever L-Connect last displayed. Templates are only listed while the screen is in L-Connect mode: apply an L-Connect theme once, then edit this theme to pick a template.</p>
          )}
          {lighting.screen && lighting.screen.mode !== draft.Screen && <Banner tone="warning">Switching the screen's mode makes every monitor blink once.</Banner>}
        </Part>

        <Part description="The HydroShift II OLED screen." included={cooler !== null} onInclude={(included) => (included ? void useCurrentCooler() : set({ Cooler: null }))} title="Cooler screen">
          {cooler && (
            <div className="flex flex-wrap items-center gap-4">
              <div className="w-40 shrink-0">
                <CoolerThumb cooler={cooler} templates={templates} />
              </div>
              <div className="min-w-0 flex-1 basis-40">
                <p className="text-body">{coolerNames[cooler.Look]}</p>
                <p className="truncate text-small text-muted">{templateLabel(cooler.Template)}</p>
              </div>
              <div className="flex flex-wrap gap-2">
                <Button onClick={useCurrentCooler} size="small" variant="secondary">
                  Use what's showing
                </Button>
                {(['2d', '3d', 'theme'] as const).map((look) => (
                  <Button key={look} onClick={() => setPicking({ kind: coolerLists[look] })} size="small" variant="secondary">
                    {coolerNames[look]}…
                  </Button>
                ))}
              </div>
            </div>
          )}
        </Part>

        <Part description="L-Connect doesn't report which template a fan shows, so pick them here." included={draft.Fans.length > 0 || picking?.kind === 'fan'} onInclude={(included) => (included ? fanGroups?.[0] && setPicking({ kind: 'fan', group: fanGroups[0] }) : set({ Fans: [] }))} title="Fan screens">
          {fanGroups === null ? (
            <p className="text-small text-muted">Asking L-Connect…</p>
          ) : fanGroups.length === 0 ? (
            <p className="text-small text-muted">No LCD fans found.</p>
          ) : (
            fanGroups.map((group) => (
              <div className="grid gap-2" key={group.hubId}>
                <div className="flex items-center justify-between gap-3">
                  <span className="text-small">{group.name}</span>
                  <Button onClick={() => setPicking({ kind: 'fan', group })} size="small" variant="secondary">
                    Pick…
                  </Button>
                </div>
                <div className="flex flex-wrap gap-2">
                  {draft.Fans.filter((fan) => fan.Hub === group.hubId).map((fan) => (
                    <span className="flex items-center gap-2 rounded-field border border-line-soft py-1 pr-1 pl-1.5" key={`${fan.Pos}${fan.All}`}>
                      <FanThumb fan={fan} templates={templates} />
                      <span className="text-small">{fan.All || fan.Scope > 0 ? 'All screens' : `Screen ${fan.Pos}`}</span>
                      <span className="text-micro text-muted">{templateLabel(fan.Template)}</span>
                      <IconButton icon="x" label="Remove" onClick={() => set({ Fans: draft.Fans.filter((other) => other !== fan) })} size="small" />
                    </span>
                  ))}
                </div>
              </div>
            ))
          )}
        </Part>

        {(app.keyboard || draft.Keyboard) && (
          <Part description="Own lighting or follow the case." included={draft.Keyboard !== null} onInclude={(included) => set({ Keyboard: included ? newKeyboardLook() : null })} title="Keyboard lighting">
            {draft.Keyboard && <KeyboardLookFields look={draft.Keyboard} onChange={(Keyboard) => set({ Keyboard })} />}
          </Part>
        )}

        {(app.micLights || draft.Mic) && (
          <Part description="The ring on the microphone." included={draft.Mic !== null} onInclude={(included) => set({ Mic: included ? newMicLook() : null })} title="Mic lighting">
            {draft.Mic && <MicLookFields look={draft.Mic} onChange={(Mic) => set({ Mic })} />}
          </Part>
        )}
      </div>
      {picking && (
        <ScreenPicker
          current={picking.kind === 'fan' ? '' : (cooler?.Template ?? '')}
          kind={picking.kind}
          onChoose={(item, target) => {
            if (picking.group) chooseFan(picking.group, item, target);
            else set({ Cooler: { Look: (Object.keys(coolerLists) as (keyof typeof coolerLists)[]).find((look) => coolerLists[look] === picking.kind)!, Template: item.id } });
          }}
          onClose={() => setPicking(null)}
          screens={picking.group?.screens.length}
          targets={picking.group ? ([...picking.group.screens.map((screen) => ({ value: String(screen.pos), label: `Screen ${screen.pos}` })), { value: 'all', label: 'All screens' }] satisfies Choice[]) : undefined}
          title={picking.group ? `Choose a template for ${picking.group.name}` : 'Choose a cooler look'}
          wide={picking.kind !== 'fan' && picking.kind !== 'cooler3d'}
        />
      )}
    </Dialog>
  );
}

export function ThemesSection() {
  const { lighting, setLighting } = useLive();
  const { apply, feedback, error, busy } = useApplyTheme();
  const [editing, setEditing] = useState<LightingTheme | null>(null);
  const [deleting, setDeleting] = useState<LightingTheme | null>(null);
  const templates = useThemeTemplates(lighting?.themes ?? []);
  const summary = useSummary();
  if (!lighting) return null;
  return (
    <div className="grid gap-4">
      <SectionHeading description="A theme sets the whole rig at once: lighting, the 9.2″ screen, the cooler, the fans, the keyboard and the mic. Each part is optional." title="Themes" />
      {error && <Banner title={error} tone="danger" />}
      {feedback}
      <OptionGrid min="17rem">
        {lighting.themes.map((theme) => {
          const active = theme.Id === lighting.activeTheme;
          return (
            <div className="profile-card" data-active={active} data-fav={fav.theme(theme.Id)} key={theme.Id}>
              <button aria-label={`Apply ${theme.Name}`} aria-pressed={active} className="grid gap-2.5 bg-transparent p-0 text-left disabled:opacity-55" disabled={!lighting.available || busy} onClick={() => apply(theme)} type="button">
                <ThemePreview templates={templates} theme={theme} />
                <span className="flex min-w-0 items-center gap-2 pr-9">
                  <span className="truncate text-body">{theme.Name}</span>
                  {active && <Badge tone="accent">Active</Badge>}
                </span>
              </button>
              <p className="-mt-1.5 truncate pr-9 text-small text-muted">{summary(theme)}</p>
              <div className="absolute right-1.5 bottom-1.5">
                <Menu
                  items={[
                    { label: 'Edit', icon: 'edit', onSelect: () => setEditing(theme) },
                    { label: 'Duplicate', icon: 'copy', onSelect: () => setEditing({ ...structuredClone(theme), Id: '', Name: `${theme.Name} copy` }) },
                    { label: 'Delete', icon: 'trash', tone: 'danger', onSelect: () => setDeleting(theme), separated: true },
                  ]}
                  label={`${theme.Name} actions`}
                  size="small"
                />
              </div>
            </div>
          );
        })}
        <button className="profile-card min-h-28" data-new="true" disabled={!lighting.available} onClick={() => setEditing({ ...blankTheme, Profile: lighting.activeProfile })} type="button">
          <Icon name="plus" size={20} />
          <span className="text-small">New theme</span>
        </button>
      </OptionGrid>
      {editing && <ThemeDialog onClose={() => setEditing(null)} theme={editing} />}
      {deleting && (
        <ConfirmDialog
          confirmLabel="Delete"
          onClose={() => setDeleting(null)}
          onConfirm={async () => setLighting(await host.call('lighting.theme.delete', { id: deleting.Id }))}
          title={`Delete ${deleting.Name}?`}
          tone="danger"
        >
          The lighting and the screens stay as they are.
        </ConfirmDialog>
      )}
    </div>
  );
}

export function ThemesStrip() {
  const { lighting } = useLive();
  const { apply, feedback, error, busy } = useApplyTheme();
  const templates = useThemeTemplates(lighting?.themes ?? []);
  if (!lighting || lighting.themes.length === 0) return null;
  return (
    <section className="grid gap-2.5">
      <SectionHeading
        action={
          <Button onClick={() => (location.hash = '#/lights?tab=themes')} size="small" variant="text">
            Manage
          </Button>
        }
        description="Lighting, the 9.2″ screen, the cooler, the fans, the keyboard and the mic in one go."
        title="Themes"
      />
      {error && <Banner title={error} tone="danger" />}
      {feedback}
      <OptionGrid min="13rem">
        {lighting.themes.map((theme) => {
          const active = theme.Id === lighting.activeTheme;
          return (
            <button aria-pressed={active} className="profile-card text-left disabled:opacity-55" data-active={active} data-fav={fav.theme(theme.Id)} disabled={!lighting.available || busy} key={theme.Id} onClick={() => apply(theme)} type="button">
              <ThemePreview templates={templates} theme={theme} />
              <span className="flex min-w-0 items-center gap-2">
                <span className="truncate text-small">{theme.Name}</span>
                {active && <Badge tone="accent">Active</Badge>}
              </span>
            </button>
          );
        })}
      </OptionGrid>
    </section>
  );
}
