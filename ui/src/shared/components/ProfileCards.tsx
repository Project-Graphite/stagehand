import { Badge, Banner, Button, ConfirmDialog, Dialog, Icon, Menu, OptionGrid, TextField } from './ui/index.ts';
import './lighting.css';
import { useState } from 'react';
import { host, type LightingProfile } from '../bridge/bridge.ts';
import { fav } from '../utils/favourites.ts';
import { profileColours, stripColours } from '../utils/lighting.ts';
import { useLive } from '../store/store.tsx';
import { EffectStrip } from './EffectStrip.tsx';

export function NameDialog({ title, initial, onClose, onSubmit }: { title: string; initial: string; onClose: () => void; onSubmit: (name: string) => Promise<void> }) {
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

export function ProfilePreview({ profile, size }: { profile: LightingProfile; size?: 'thin' }) {
  const { lighting } = useLive();
  const effects = lighting!.effects;
  if (profile.Together) return <EffectStrip colours={stripColours(profile.All)} effect={profile.All.Effect} size={size} />;
  const colours = profileColours(profile, effects);
  const step = 100 / colours.length;
  return (
    <div aria-hidden="true" className="fx" data-size={size}>
      <div className="fx-fill" style={{ background: `linear-gradient(90deg, ${colours.map((colour, index) => `${colour} ${index * step}% ${(index + 1) * step}%`).join(', ')})` }} />
    </div>
  );
}

type Dialogs = { kind: 'new' } | { kind: 'copy' | 'rename' | 'delete'; profile: LightingProfile } | null;

export function ProfileCards() {
  const { lighting, setLighting } = useLive();
  const [dialog, setDialog] = useState<Dialogs>(null);
  const [error, setError] = useState('');
  if (!lighting) return null;
  const close = () => setDialog(null);
  const apply = async (id: string) => {
    setError('');
    try {
      setLighting(await host.call('lighting.profile.apply', { id }));
    } catch (failure) {
      setError((failure as Error).message);
    }
  };
  return (
    <div className="grid gap-3">
      {error && <Banner tone="danger">{error}</Banner>}
      <OptionGrid min="13rem">
        {lighting.profiles.map((profile) => {
          const active = profile.Id === lighting.activeProfile;
          const effect = lighting.effects.find((info) => info.Id === profile.All.Effect);
          return (
            <div className="profile-card" data-active={active} data-fav={fav.profile(profile.Id)} key={profile.Id}>
              <button aria-label={`Apply ${profile.Name}`} aria-pressed={active} className="grid gap-2.5 bg-transparent p-0 text-left disabled:opacity-55" disabled={!lighting.available} onClick={() => apply(profile.Id)} type="button">
                <ProfilePreview profile={profile} />
                <span className="flex min-w-0 items-center gap-2 pr-9">
                  <span className="truncate text-body">{profile.Name}</span>
                  {active && <Badge tone="accent">Active</Badge>}
                </span>
              </button>
              <p className="-mt-1.5 truncate pr-9 text-small text-muted">{profile.Together ? `${effect?.Name ?? 'Effect'} on every device` : `Per device · ${profile.Devices.filter((device) => device.Included).length} lights`}</p>
              <div className="absolute right-1.5 bottom-1.5">
                <Menu
                  items={[
                    { label: 'Duplicate', icon: 'copy', onSelect: () => setDialog({ kind: 'copy', profile }) },
                    { label: 'Rename', icon: 'edit', onSelect: () => setDialog({ kind: 'rename', profile }) },
                    { label: 'Delete', icon: 'trash', tone: 'danger', onSelect: () => setDialog({ kind: 'delete', profile }), separated: true },
                  ]}
                  label={`${profile.Name} actions`}
                  size="small"
                />
              </div>
            </div>
          );
        })}
        <button className="profile-card min-h-28" data-new="true" disabled={!lighting.available} onClick={() => setDialog({ kind: 'new' })} type="button">
          <Icon name="plus" size={20} />
          <span className="text-small">New profile</span>
        </button>
      </OptionGrid>
      {dialog?.kind === 'new' && <NameDialog initial="" onClose={close} onSubmit={async (name) => setLighting(await host.call('lighting.profile.create', { name, copyFrom: '' }))} title="New profile" />}
      {dialog?.kind === 'copy' && (
        <NameDialog initial={`${dialog.profile.Name} copy`} onClose={close} onSubmit={async (name) => setLighting(await host.call('lighting.profile.create', { name, copyFrom: dialog.profile.Id }))} title="Duplicate profile" />
      )}
      {dialog?.kind === 'rename' && (
        <NameDialog initial={dialog.profile.Name} onClose={close} onSubmit={async (name) => setLighting(await host.call('lighting.profile.save', { profile: { ...dialog.profile, Name: name } }))} title="Rename profile" />
      )}
      {dialog?.kind === 'delete' && (
        <ConfirmDialog confirmLabel="Delete" onClose={close} onConfirm={async () => setLighting(await host.call('lighting.profile.delete', { id: dialog.profile.Id }))} title={`Delete ${dialog.profile.Name}?`} tone="danger">
          The lights keep their current look until you apply another profile.
        </ConfirmDialog>
      )}
    </div>
  );
}
