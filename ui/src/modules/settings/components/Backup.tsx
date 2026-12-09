import { useState } from 'react';
import { host, type BackupChange, type BackupPreview } from '../../../shared/bridge/bridge.ts';
import { Badge, Banner, Button, Checkbox, Dialog, Row, Section } from '../../../shared/components/ui/index.ts';

const groups = [
  { key: 'added', label: 'Added', tone: 'live' },
  { key: 'changed', label: 'Changed', tone: 'wip' },
  { key: 'removed', label: 'Removed', tone: 'muted' },
] as const;

function ChangeLines({ change }: { change: BackupChange }) {
  return (
    <div className="grid gap-1">
      <p className="text-small text-ink">{change.area === 'Values' ? 'Values' : change.area}</p>
      {groups.map(({ key, label, tone }) =>
        change[key].length > 0 ? (
          <p className="flex min-w-0 items-baseline gap-2 text-small text-muted" key={key}>
            <Badge tone={tone}>{label}</Badge>
            <span className="min-w-0 truncate" title={change[key].join(', ')}>
              {change[key].join(', ')}
            </span>
          </p>
        ) : null,
      )}
    </div>
  );
}

function RestoreDialog({ preview, onClose }: { preview: BackupPreview; onClose: () => void }) {
  const [chosen, setChosen] = useState(() => preview.parts.filter((part) => part.changes.length > 0).map((part) => part.id));
  const [state, setState] = useState<'ready' | 'working' | 'done'>('ready');
  const [error, setError] = useState('');

  const restore = async () => {
    setState('working');
    setError('');
    try {
      await host.call('backup.restore', { parts: chosen });
      setState('done');
      setTimeout(() => location.reload(), 900);
    } catch (failure) {
      setError((failure as Error).message);
      setState('ready');
    }
  };

  return (
    <Dialog
      footer={
        <>
          <Button disabled={state !== 'ready'} onClick={onClose}>
            Cancel
          </Button>
          <Button disabled={chosen.length === 0 || state !== 'ready'} onClick={restore} variant="primary">
            {state === 'working' ? 'Restoring…' : state === 'done' ? 'Restored' : 'Restore selected'}
          </Button>
        </>
      }
      onClose={() => state === 'ready' && onClose()}
      title="Restore a backup"
      width="40rem"
    >
      <div className="grid gap-4">
        <p className="text-small text-muted">
          {preview.name}
          {preview.created && ` · made ${new Date(preview.created).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })}`}
        </p>
        <div className="grid gap-2">
          {preview.parts.map((part) => (
            <div className="panel grid gap-2.5 p-3" key={part.id}>
              <Checkbox
                checked={chosen.includes(part.id)}
                label={part.label}
                onChange={(on) => setChosen(on ? [...chosen, part.id] : chosen.filter((id) => id !== part.id))}
              />
              {part.changes.length === 0 ? <p className="pl-7 text-small text-muted">Already the same as now.</p> : <div className="grid gap-2.5 pl-7">{part.changes.map((change) => <ChangeLines change={change} key={change.area} />)}</div>}
            </div>
          ))}
        </div>
        <Banner tone="warning">Restoring replaces the ticked parts with the backup. Back up what you have now first if you might want it again.</Banner>
        {state === 'done' && <Banner tone="info">Restored. Reloading the settings…</Banner>}
        {error && <Banner tone="danger">{error}</Banner>}
      </div>
    </Dialog>
  );
}

export function BackupSection() {
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [preview, setPreview] = useState<BackupPreview | null>(null);

  const run = async (work: () => Promise<void>) => {
    setBusy(true);
    setMessage('');
    setError('');
    try {
      await work();
    } catch (failure) {
      setError((failure as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Section title="Backup and restore" description="Settings, scenes, lighting profiles and themes, automation rules and saved keymaps in one .zip file.">
      {error && <Banner tone="danger">{error}</Banner>}
      {message && <Banner tone="info">{message}</Banner>}
      <Row hint="Asks where to save the file." label="Back up everything">
        <Button disabled={busy} icon="upload" onClick={() =>
            run(async () => {
              if (await host.call('backup.export')) setMessage('Backup saved.');
            })
          } size="small">
          Back up…
        </Button>
      </Row>
      <Row hint="Shows what would change before anything is written." label="Restore from a backup">
        <Button disabled={busy} onClick={() => run(async () => setPreview(await host.call('backup.open')))} size="small">
          Choose a backup…
        </Button>
      </Row>
      {preview && <RestoreDialog onClose={() => setPreview(null)} preview={preview} />}
    </Section>
  );
}
