import { Badge, Banner, Button, ConfirmDialog, Dialog, Icon, Menu, OptionGrid, Row, SectionHeading, SegmentedControl, Select, TextField } from './ui/index.ts';
import './lighting.css';
import { useState } from 'react';
import { host, type LightingTheme } from '../bridge.ts';
import { fav } from '../favourites.ts';
import { profileColours, stripColours } from '../lighting.ts';
import { useStore } from '../store.tsx';
import { EffectStrip } from './EffectStrip.tsx';

const keep = 'keep';

export function ProfilePicker() {
  const { lighting, setLighting } = useStore();
  const [error, setError] = useState('');
  if (!lighting || lighting.profiles.length === 0) return null;
  const apply = async (id: string) => {
    setError('');
    try {
      setLighting(await host.call('lighting.profile.apply', { id }));
    } catch (failure) {
      setError((failure as Error).message);
    }
  };
  return (
    <Row hint={error && <span className="text-danger">{error}</span>} label="Lighting profile">
      <Select size="small"
        aria-label="Lighting profile"
        disabled={!lighting.available}
        onChange={apply}
        options={lighting.profiles.map((profile) => ({ value: profile.Id, label: profile.Name }))}
        placeholder="No profile"
        value={lighting.activeProfile}
      />
    </Row>
  );
}

export function useApplyTheme() {
  const { lighting, setLighting, reloadLighting } = useStore();
  const [pending, setPending] = useState<LightingTheme | null>(null);
  const [error, setError] = useState('');
  const run = async (theme: LightingTheme) => {
    setLighting(await host.call('lighting.theme.apply', { id: theme.Id }));
    reloadLighting();
  };
  const apply = async (theme: LightingTheme) => {
    if (lighting?.screen && lighting.screen.mode !== theme.Screen) return setPending(theme);
    setError('');
    try {
      await run(theme);
    } catch (failure) {
      setError((failure as Error).message);
    }
  };
  const dialog = pending && (
    <ConfirmDialog confirmLabel="Switch and apply" onClose={() => setPending(null)} onConfirm={() => run(pending)} title={`Apply ${pending.Name}?`}>
      <p>This switches the case screen to {pending.Screen === 'L-Connect' ? 'L-Connect' : 'Stagehand'} mode. Every monitor will blink once while Windows rearranges the displays.</p>
    </ConfirmDialog>
  );
  return { apply, dialog, error };
}

export function ThemePicker() {
  const { lighting } = useStore();
  const { apply, dialog, error } = useApplyTheme();
  if (!lighting || lighting.themes.length === 0) return null;
  return (
    <>
      <Row hint={error && <span className="text-danger">{error}</span>} label="Theme">
        <Select size="small"
          aria-label="Theme"
          disabled={!lighting.available}
          onChange={(id) => apply(lighting.themes.find((theme) => theme.Id === id)!)}
          options={lighting.themes.map((theme) => ({ value: theme.Id, label: theme.Name }))}
          placeholder="No theme"
          value={lighting.activeTheme}
        />
      </Row>
      {dialog}
    </>
  );
}

function ThemeDialog({ theme, onClose }: { theme: LightingTheme; onClose: () => void }) {
  const { lighting, setLighting } = useStore();
  const [draft, setDraft] = useState(theme);
  const [error, setError] = useState('');
  if (!lighting) return null;
  const templates = lighting.screen?.templates;
  const save = async () => {
    try {
      setLighting(await host.call('lighting.theme.save', { theme: draft }));
      onClose();
    } catch (failure) {
      setError((failure as Error).message);
    }
  };
  return (
    <Dialog onClose={onClose} title={theme.Id ? 'Edit theme' : 'New theme'}>
      <div className="mt-5 grid gap-5">
        <TextField autoFocus label="Name" onChange={(event) => setDraft({ ...draft, Name: event.target.value })} value={draft.Name} />
        <Select size="small"
          label="Lighting profile"
          onChange={(Profile) => setDraft({ ...draft, Profile: Profile === keep ? '' : Profile })}
          options={[{ value: keep, label: 'Keep the current lighting' }, ...lighting.profiles.map((profile) => ({ value: profile.Id, label: profile.Name }))]}
          value={draft.Profile || keep}
        />
        <div className="grid gap-2">
          <p className="text-small text-muted">Case screen</p>
          <SegmentedControl
            label="Case screen"
            onChange={(Screen) => setDraft({ ...draft, Screen })}
            options={[
              { value: 'Stagehand', label: 'Stagehand lyrics' },
              { value: 'L-Connect', label: 'L-Connect theme' },
            ]}
            value={draft.Screen}
          />
        </div>
        {draft.Screen === 'L-Connect' &&
          (templates ? (
            <Select size="small"
              label="L-Connect screen template"
              onChange={(Template) => setDraft({ ...draft, Template: Template === keep ? '' : Template })}
              options={[{ value: keep, label: 'Whatever L-Connect last showed' }, ...templates.map((template) => ({ value: template.id, label: `${template.id}${template.landscape ? '' : ' (portrait)'}` }))]}
              value={draft.Template || keep}
            />
          ) : (
            <p className="text-small text-muted">The screen shows whatever L-Connect last displayed. Templates are only listed while the screen is in L-Connect mode: apply an L-Connect theme once, then edit this theme to pick a template.</p>
          ))}
        <Banner tone="warning">Changing the screen mode makes every monitor blink once.</Banner>
        {error && <Banner tone="danger">{error}</Banner>}
        <div className="flex justify-end gap-3">
          <Button onClick={onClose}>Cancel</Button>
          <Button disabled={!draft.Name.trim()} onClick={save} variant="primary">
            Save
          </Button>
        </div>
      </div>
    </Dialog>
  );
}

const blankTheme: LightingTheme = { Id: '', Name: '', Profile: '', Screen: 'Stagehand', Template: '' };

export function ThemeStrip({ theme }: { theme: LightingTheme }) {
  const { lighting } = useStore();
  const profile = lighting!.profiles.find((existing) => existing.Id === theme.Profile);
  if (!profile) return <div aria-hidden="true" className="fx"><div className="fx-fill" style={{ background: 'repeating-linear-gradient(135deg, var(--color-line) 0 6px, var(--color-line-soft) 6px 12px)' }} /></div>;
  return profile.Together ? <EffectStrip colours={stripColours(profile.All)} effect={profile.All.Effect} /> : <EffectStrip colours={profileColours(profile, lighting!.effects)} effect={3} />;
}

export function ThemesSection() {
  const { lighting, setLighting } = useStore();
  const { apply, dialog, error } = useApplyTheme();
  const [editing, setEditing] = useState<LightingTheme | null>(null);
  const [deleting, setDeleting] = useState<LightingTheme | null>(null);
  if (!lighting) return null;
  return (
    <div className="grid gap-4">
      <SectionHeading description="A theme is a lighting profile plus what the case screen shows. Applying one switches both." title="Themes" />
      {error && <Banner tone="danger">{error}</Banner>}
      <OptionGrid min="14rem">
        {lighting.themes.map((theme) => {
          const active = theme.Id === lighting.activeTheme;
          return (
            <div className="profile-card" data-active={active} data-fav={fav.theme(theme.Id)} key={theme.Id}>
              <button aria-label={`Apply ${theme.Name}`} aria-pressed={active} className="grid gap-2.5 bg-transparent p-0 text-left disabled:opacity-55" disabled={!lighting.available} onClick={() => apply(theme)} type="button">
                <ThemeStrip theme={theme} />
                <span className="flex min-w-0 items-center gap-2 pr-9">
                  <span className="truncate text-body">{theme.Name}</span>
                  {active && <Badge tone="accent">Active</Badge>}
                </span>
              </button>
              <p className="-mt-1.5 truncate pr-9 text-small text-muted">
                {lighting.profiles.find((profile) => profile.Id === theme.Profile)?.Name ?? 'Current lighting'} · {theme.Screen === 'L-Connect' ? 'L-Connect screen' : 'Stagehand lyrics'}
              </p>
              <div className="absolute right-1.5 bottom-1.5">
                <Menu
                  items={[
                    { label: 'Edit', icon: 'edit', onSelect: () => setEditing(theme) },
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
          The profile and the screen stay as they are.
        </ConfirmDialog>
      )}
      {dialog}
    </div>
  );
}
