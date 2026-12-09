import { useEffect, useState } from 'react';
import { host, type KeyboardState, type SavedKeymap } from '../../../shared/bridge/bridge.ts';
import { exportVia, keysPerLayer, parseVia } from '../utils/via.ts';
import { NameDialog } from '../../../shared/components/ProfileCards.tsx';
import { Banner, Button, ConfirmDialog, Dialog, Meter, Menu, Note, Row, Section } from '../../../shared/components/ui/index.ts';

type Pending = { kind: 'save' } | { kind: 'rename' | 'delete' | 'switch'; saved: SavedKeymap };

const viaFilter = 'VIA keymap|*.json';

function uniqueName(name: string, list: SavedKeymap[]) {
  const taken = (candidate: string) => list.some((saved) => saved.Name.toLowerCase() === candidate.toLowerCase());
  let candidate = name;
  for (let number = 2; taken(candidate); number++) candidate = `${name} (${number})`;
  return candidate;
}

function changesBetween(current: KeyboardState, saved: SavedKeymap) {
  const keys = saved.Keymap.flatMap((code, index) => (code !== current.keymap[index] ? [index] : []));
  const knobs = saved.Encoders && current.encoders ? saved.Encoders.filter((code, index) => code !== current.encoders![index]).length : 0;
  return { keys: keys.length, knobs, layers: new Set(keys.map((index) => Math.floor(index / keysPerLayer))).size, fits: saved.Keymap.length === current.keymap.length };
}

const plural = (count: number, word: string) => `${count} ${word}${count === 1 ? '' : 's'}`;

function SwitchDialog({ saved, onClose, onApplied }: { saved: SavedKeymap; onClose: () => void; onApplied: (state: KeyboardState) => void }) {
  const [current, setCurrent] = useState<KeyboardState | null>(null);
  const [progress, setProgress] = useState<number | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    host.call('keyboard.get').then(setCurrent, (failure: Error) => setError(failure.message));
    return host.on('keymapProgress', setProgress);
  }, []);
  const changes = current && changesBetween(current, saved);
  const writing = progress !== null;

  const apply = async () => {
    setError('');
    setProgress(0);
    try {
      onApplied(await host.call('keymaps.apply', { id: saved.Id }));
      onClose();
    } catch (failure) {
      setError((failure as Error).message);
      setProgress(null);
    }
  };

  return (
    <Dialog
      footer={
        <>
          <Button disabled={writing} onClick={onClose}>
            Cancel
          </Button>
          <Button disabled={!changes || !changes.fits || changes.keys + changes.knobs === 0 || writing} onClick={apply} variant="primary">
            {writing ? 'Writing…' : 'Switch keymap'}
          </Button>
        </>
      }
      onClose={() => !writing && onClose()}
      title={`Switch to ${saved.Name}?`}
      width="30rem"
    >
      <div className="grid gap-3 text-small text-muted">
        {!current && !error && <p>Reading the keyboard…</p>}
        {changes && !changes.fits && <p>This keymap has a different number of layers than the keyboard, so it can't be written.</p>}
        {changes?.fits && changes.keys + changes.knobs === 0 && <p>The keyboard already has this keymap.</p>}
        {changes?.fits && changes.keys + changes.knobs > 0 && (
          <p>
            This rewrites {plural(changes.keys, 'key')} on {plural(changes.layers, 'layer')}
            {changes.knobs > 0 && ` and ${plural(changes.knobs, 'knob key')}`}. The current keymap is replaced, so save it first if you want it back. Macros and lighting stay as they are. Close VIA before you switch.
          </p>
        )}
        {writing && <Meter label="Writing the keymap" value={progress} />}
        {error && <Banner tone="danger">{error}</Banner>}
      </div>
    </Dialog>
  );
}

export function Keymaps({ state, onApplied }: { state: KeyboardState; onApplied: (state: KeyboardState) => void }) {
  const [list, setList] = useState<SavedKeymap[] | null>(null);
  const [pending, setPending] = useState<Pending | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    host.call('keymaps.get').then(setList, (failure: Error) => setError(failure.message));
  }, []);

  const attempt = async (work: () => Promise<void>) => {
    setError('');
    try {
      await work();
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  const exportKeymap = (name: string, keymap: number[], encoders: number[] | null) =>
    attempt(async () => void (await host.call('dialog.saveText', { title: 'Export a VIA keymap', filter: viaFilter, fileName: `${name}.json`, text: exportVia(name, keymap, encoders) })));

  const importKeymap = () =>
    attempt(async () => {
      const picked = await host.call('dialog.openText', { title: 'Import a VIA keymap', filter: viaFilter });
      if (!picked) return;
      const via = parseVia(picked.text, state.layers, picked.name);
      setList(await host.call('keymaps.add', { name: uniqueName(via.name, list ?? []), keymap: via.keymap, encoders: via.encoders }));
    });

  const exportCurrent = () =>
    attempt(async () => {
      const current = await host.call('keyboard.get');
      await exportKeymap('AL80 keymap', current.keymap, current.encoders);
    });

  return (
    <Section
      title="Saved keymaps"
      description="Keep named copies of the keymap and switch between them. Switching rewrites the keys on the keyboard, like VIA's load."
      action={
        <div className="flex flex-wrap gap-2">
          <Button onClick={importKeymap} size="small" variant="text">
            Import VIA…
          </Button>
          <Button onClick={exportCurrent} size="small" variant="text">
            Export VIA…
          </Button>
          <Button icon="plus" onClick={() => setPending({ kind: 'save' })} size="small" variant="secondary">
            Save current
          </Button>
        </div>
      }
    >
      {error && <Banner tone="danger">{error}</Banner>}
      {list?.map((saved) => (
        <Row hint={`${plural(saved.Keymap.length / keysPerLayer, 'layer')} · saved ${new Date(saved.Saved).toLocaleDateString(undefined, { dateStyle: 'medium' })}`} key={saved.Id} label={saved.Name}>
          <Button onClick={() => setPending({ kind: 'switch', saved })} size="small">
            Switch
          </Button>
          <Menu
            items={[
              { label: 'Rename', icon: 'edit', onSelect: () => setPending({ kind: 'rename', saved }) },
              { label: 'Export as VIA JSON', icon: 'external', onSelect: () => void exportKeymap(saved.Name, saved.Keymap, saved.Encoders) },
              { label: 'Delete', icon: 'trash', tone: 'danger', onSelect: () => setPending({ kind: 'delete', saved }), separated: true },
            ]}
            label={`${saved.Name} actions`}
            size="small"
          />
        </Row>
      ))}
      {list?.length === 0 && <Note>Nothing saved yet. Save the keymap as it is now before you try another one, or import a VIA JSON file.</Note>}
      {!list && !error && <Note>Loading…</Note>}
      {pending?.kind === 'save' && (
        <NameDialog
          initial={uniqueName('My keymap', list ?? [])}
          onClose={() => setPending(null)}
          onSubmit={async (name) => setList(await host.call('keymaps.save', { name }))}
          title="Save the current keymap"
        />
      )}
      {pending?.kind === 'rename' && (
        <NameDialog
          initial={pending.saved.Name}
          onClose={() => setPending(null)}
          onSubmit={async (name) => setList(await host.call('keymaps.rename', { id: pending.saved.Id, name }))}
          title="Rename the keymap"
        />
      )}
      {pending?.kind === 'delete' && (
        <ConfirmDialog confirmLabel="Delete" onClose={() => setPending(null)} onConfirm={async () => setList(await host.call('keymaps.delete', { id: pending.saved.Id }))} title={`Delete ${pending.saved.Name}?`} tone="danger">
          The keyboard keeps whatever keymap it has now.
        </ConfirmDialog>
      )}
      {pending?.kind === 'switch' && <SwitchDialog onApplied={onApplied} onClose={() => setPending(null)} saved={pending.saved} />}
    </Section>
  );
}
