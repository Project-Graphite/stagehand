import { Banner, Button, ConfirmDialog, Dialog, Icon, Menu, SegmentedControl, Select, TextField } from '@project-graphite/ui';
import { useState } from 'react';
import { host, type LightingProfile, type LightingTheme } from '../bridge.ts';
import { useStore } from '../store.tsx';
import { Note, Row, Section } from './Section.tsx';

const keep = 'keep';

function NameDialog({ title, initial, onClose, onSubmit }: { title: string; initial: string; onClose: () => void; onSubmit: (name: string) => Promise<void> }) {
  const [name, setName] = useState(initial);
  const [error, setError] = useState('');
  const submit = async () => {
    try {
      await onSubmit(name.trim());
      onClose();
    } catch (failure) {
      setError((failure as Error).message);
    }
  };
  return (
    <Dialog onClose={onClose} title={title}>
      <div className="mt-5 grid gap-5">
        <TextField autoFocus error={error} label="Name" onChange={(event) => setName(event.target.value)} onKeyDown={(event) => event.key === 'Enter' && name.trim() && submit()} value={name} />
        <div className="flex justify-end gap-3">
          <Button onClick={onClose}>Cancel</Button>
          <Button disabled={!name.trim()} onClick={submit} variant="primary">
            Save
          </Button>
        </div>
      </div>
    </Dialog>
  );
}

export function ProfilePicker({ manage }: { manage?: boolean }) {
  const { lighting, setLighting } = useStore();
  const [dialog, setDialog] = useState<'new' | 'copy' | 'rename' | 'delete' | null>(null);
  const [error, setError] = useState('');
  if (!lighting || (!manage && lighting.profiles.length === 0)) return null;
  const active = lighting.profiles.find((profile) => profile.Id === lighting.activeProfile);
  const close = () => setDialog(null);
  const apply = async (id: string) => {
    setError('');
    try {
      setLighting(await host.call('lighting.profile.apply', { id }));
    } catch (failure) {
      setError((failure as Error).message);
    }
  };
  const select = (
    <Select size="small"
      aria-label="Lighting profile"
      disabled={!lighting.available || lighting.profiles.length === 0}
      onChange={apply}
      options={lighting.profiles.map((profile) => ({ value: profile.Id, label: profile.Name }))}
      placeholder="No profile"
      value={active?.Id ?? ''}
    />
  );
  if (!manage) {
    return (
      <Row hint={error && <span className="text-danger">{error}</span>} label="Lighting profile">
        {select}
      </Row>
    );
  }
  return (
    <>
      <Row hint={error ? <span className="text-danger">{error}</span> : 'Each profile is a complete set of lighting settings.'} label="Profile">
        {select}
        <Button disabled={!lighting.available} onClick={() => setDialog('new')} size="small" variant="secondary">
          New
        </Button>
        {active && (
          <Menu
            items={[
              { label: 'Duplicate', onSelect: () => setDialog('copy') },
              { label: 'Rename', onSelect: () => setDialog('rename') },
              { label: 'Delete', onSelect: () => setDialog('delete'), separated: true },
            ]}
            label="Profile actions"
            trigger={<Icon name="more" size={18} />}
            triggerLabel="Profile actions"
          />
        )}
      </Row>
      {dialog === 'new' && (
        <NameDialog initial="" onClose={close} onSubmit={async (name) => setLighting(await host.call('lighting.profile.create', { name, copyFrom: '' }))} title="New profile" />
      )}
      {dialog === 'copy' && active && (
        <NameDialog initial={`${active.Name} copy`} onClose={close} onSubmit={async (name) => setLighting(await host.call('lighting.profile.create', { name, copyFrom: active.Id }))} title="Duplicate profile" />
      )}
      {dialog === 'rename' && active && (
        <NameDialog initial={active.Name} onClose={close} onSubmit={async (name) => setLighting(await host.call('lighting.profile.save', { profile: { ...active, Name: name } }))} title="Rename profile" />
      )}
      {dialog === 'delete' && active && (
        <ConfirmDialog
          confirmLabel="Delete"
          onClose={close}
          onConfirm={async () => setLighting(await host.call('lighting.profile.delete', { id: active.Id }))}
          title={`Delete ${active.Name}?`}
          tone="danger"
        >
          The lights keep their current look until you apply another profile.
        </ConfirmDialog>
      )}
    </>
  );
}

function useApplyTheme() {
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

export function ThemesSection() {
  const { lighting, setLighting } = useStore();
  const { apply, dialog, error } = useApplyTheme();
  const [editing, setEditing] = useState<LightingTheme | null>(null);
  const [deleting, setDeleting] = useState<LightingTheme | null>(null);
  if (!lighting) return null;
  return (
    <Section
      action={
        <Button disabled={!lighting.available} onClick={() => setEditing({ ...blankTheme, Profile: lighting.activeProfile })} size="small" variant="secondary">
          New theme
        </Button>
      }
      description="A theme is a lighting profile plus what the case screen shows."
      title="Themes"
    >
      {lighting.themes.length === 0 && <Note>No themes yet.</Note>}
      {lighting.themes.map((theme) => (
        <Row
          hint={`${lighting.profiles.find((profile: LightingProfile) => profile.Id === theme.Profile)?.Name ?? 'Current lighting'} · ${theme.Screen === 'L-Connect' ? 'L-Connect screen' : 'Stagehand lyrics'}`}
          key={theme.Id}
          label={theme.Id === lighting.activeTheme ? `${theme.Name} (active)` : theme.Name}
        >
          <Button disabled={!lighting.available} onClick={() => apply(theme)} size="small" variant="secondary">
            Apply
          </Button>
          <Button onClick={() => setEditing(theme)} size="small" variant="text">
            Edit
          </Button>
          <Button onClick={() => setDeleting(theme)} size="small" variant="text">
            Delete
          </Button>
        </Row>
      ))}
      {error && <Note>{error}</Note>}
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
    </Section>
  );
}
