import Switch from '@mui/material/Switch';
import { Badge, Banner, Button, ConfirmDialog, EmptyState, IconButton, PageHeader } from '@project-graphite/ui';
import { useEffect, useState } from 'react';
import { host, type AutomationRule } from '../bridge.ts';
import { RuleEditor } from '../components/RuleEditor.tsx';
import { newTrigger, summarize } from '../rules.ts';
import { useHostEvent, useStore } from '../store.tsx';

const blankRule = (): AutomationRule => ({ Id: '', Name: 'New rule', Enabled: true, Match: 'All', Triggers: [newTrigger('game')], Actions: [] });

export function Automations() {
  const { settings, setSettings, lighting } = useStore();
  const pinned = settings.Scenes.find((scene) => scene.Id === settings.SceneOverride);
  const [rules, setRules] = useState<AutomationRule[] | null>(null);
  const [editing, setEditing] = useState<AutomationRule | null>(null);
  const [deleting, setDeleting] = useState<AutomationRule | null>(null);
  const [error, setError] = useState('');
  const state = useHostEvent('automations');
  const context = { scenes: settings.Scenes, library: lighting };

  useEffect(() => void host.call('rules.get').then(setRules), []);

  const run = async (change: Promise<AutomationRule[]>) => {
    setError('');
    try {
      setRules(await change);
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  const move = (index: number, by: number) => {
    const ids = rules!.map((rule) => rule.Id);
    ids.splice(index + by, 0, ...ids.splice(index, 1));
    return run(host.call('rules.reorder', { ids }));
  };

  return (
    <div className="grid gap-6">
      <PageHeader
        actions={
          <Button icon="plus" onClick={() => setEditing(blankRule())} variant="primary">
            Add rule
          </Button>
        }
        title="Automations"
      />
      <p className="text-small text-muted">Rules change the case screen, lights and screens by themselves while their conditions hold, and put everything back when they end. When two rules want different things, the one higher in the list wins. Switching something by hand always wins until the rule stops.</p>
      {error && <p className="text-small text-danger">{error}</p>}
      {pinned && (
        <Banner
          action={
            <Button size="small" variant="secondary" onClick={async () => setSettings(await host.call('scene.apply', { id: '' }))}>
              Back to automatic
            </Button>
          }
          tone="info"
        >
          The case screen is kept on {pinned.Name} from Home, so rules can't change the scene until it goes back to automatic.
        </Banner>
      )}

      {rules && rules.length === 0 && (
        <EmptyState action={<Button onClick={() => setEditing(blankRule())}>Add a rule</Button>} icon="repeat" title="No rules yet" variant="section">
          Add one to switch the scene, lights or screens when a game starts, at night, or when something else happens.
        </EmptyState>
      )}

      <ul className="grid gap-3">
        {rules?.map((rule, index) => {
          const active = state?.Active.includes(rule.Id);
          const covered = state?.Covered.includes(rule.Id);
          return (
            <li className="flex items-center gap-4 rounded-(--radius-panel) border border-line bg-surface/60 p-4" key={rule.Id}>
              <div className="grid shrink-0">
                <IconButton disabled={index === 0} icon="chevron-up" label={`Move ${rule.Name} up`} onClick={() => move(index, -1)} size="small" />
                <IconButton disabled={index === rules.length - 1} icon="chevron-down" label={`Move ${rule.Name} down`} onClick={() => move(index, 1)} size="small" />
              </div>
              <div className="grid min-w-0 flex-1 gap-1">
                <div className="flex flex-wrap items-center gap-2">
                  <p className={`text-body ${rule.Enabled ? 'text-ink' : 'text-muted'}`}>{rule.Name}</p>
                  {active && <Badge tone="live">{covered ? 'Active, overridden above' : 'Active now'}</Badge>}
                </div>
                <p className="truncate text-small text-muted">{summarize(rule, context)}</p>
              </div>
              <Button size="small" variant="secondary" onClick={() => setEditing(rule)}>
                Edit
              </Button>
              <Button size="small" variant="text" onClick={() => setDeleting(rule)}>
                Delete
              </Button>
              <Switch checked={rule.Enabled} onChange={(event) => run(host.call('rules.save', { rule: { ...rule, Enabled: event.target.checked } }))} slotProps={{ input: { 'aria-label': `${rule.Name} on` } }} />
            </li>
          );
        })}
      </ul>

      {editing && <RuleEditor key={editing.Id} onClose={() => setEditing(null)} onSaved={setRules} rule={editing} />}
      {deleting && (
        <ConfirmDialog
          confirmLabel="Delete rule"
          onClose={() => setDeleting(null)}
          onConfirm={async () => {
            await run(host.call('rules.delete', { id: deleting.Id }));
            setDeleting(null);
          }}
          title={`Delete ${deleting.Name}?`}
          tone="danger"
        >
          <p>Whatever it was holding goes back to normal.</p>
        </ConfirmDialog>
      )}
    </div>
  );
}
