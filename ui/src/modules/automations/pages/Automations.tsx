import { Badge, Banner, Button, ConfirmDialog, EmptyState, Menu, PageHeader, SortableList, Switch } from '../../../shared/components/ui/index.ts';
import { useEffect, useState } from 'react';
import { host, type AutomationRule } from '../../../shared/bridge/bridge.ts';
import { fav } from '../../../shared/utils/favourites.ts';
import { RuleEditor } from '../components/RuleEditor.tsx';
import { newTrigger, summarize } from '../utils/rules.ts';
import { useHostEvent, useLive, useStore } from '../../../shared/store/store.tsx';

const blankRule = (): AutomationRule => ({ Id: '', Name: 'New rule', Enabled: true, Match: 'All', Triggers: [newTrigger('game')], Actions: [] });

export function Automations() {
  const { settings, setSettings } = useStore();
  const { lighting } = useLive();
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

  const reorder = (next: AutomationRule[]) => {
    setRules(next);
    return run(host.call('rules.reorder', { ids: next.map((rule) => rule.Id) }));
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
      >
        Rules change the case screen, lights and screens by themselves while their conditions hold, and put everything back when they end. When two rules want different things, the one higher in the list wins. Switching something by hand always wins until the rule stops.
      </PageHeader>
      {error && <Banner tone="danger">{error}</Banner>}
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
        <EmptyState action={<Button onClick={() => setEditing(blankRule())}>Add a rule</Button>} icon="repeat" title="No rules yet">
          Add one to switch the scene, lights or screens when a game starts, at night, or when something else happens.
        </EmptyState>
      )}

      {rules && rules.length > 0 && (
        <SortableList
          getKey={(rule) => rule.Id}
          items={rules}
          label="Rules, highest priority first"
          onReorder={reorder}
          renderItem={(rule, { grip }) => {
            const summary = summarize(rule, context);
            const active = state?.Active.includes(rule.Id);
            return (
              <div className="panel flex items-start gap-3 p-3 pr-4" data-fav={fav.rule(rule.Id)}>
                <span className="pt-0.5">{grip}</span>
                <div className={`grid min-w-0 flex-1 gap-1.5 ${rule.Enabled ? '' : 'opacity-55'}`}>
                  <div className="flex flex-wrap items-center gap-2">
                    <button className="cursor-pointer border-0 bg-transparent p-0 text-left text-body text-ink hover:underline" onClick={() => setEditing(rule)} type="button">
                      {rule.Name}
                    </button>
                    {active && <Badge tone="live">{state?.Covered.includes(rule.Id) ? 'Active, overridden above' : 'Active now'}</Badge>}
                  </div>
                  <p className="text-small text-muted">{summary.when}</p>
                  <div className="flex flex-wrap items-center gap-1.5">
                    <span className="mr-0.5 text-small text-faint">Then</span>
                    {summary.then.length === 0 ? <span className="text-small text-muted">nothing yet</span> : summary.then.map((action) => <Badge tone="muted" key={action}>{action}</Badge>)}
                  </div>
                </div>
                <div className="flex items-center gap-1 pt-0.5">
                  <Switch checked={rule.Enabled} label={`${rule.Name} on`} onChange={(Enabled) => run(host.call('rules.save', { rule: { ...rule, Enabled } }))} />
                  <Menu
                    items={[
                      { label: 'Edit', icon: 'edit', onSelect: () => setEditing(rule) },
                      { label: 'Duplicate', icon: 'copy', onSelect: () => run(host.call('rules.save', { rule: { ...rule, Id: '', Name: `${rule.Name} copy` } })) },
                      { label: 'Delete', icon: 'trash', tone: 'danger', separated: true, onSelect: () => setDeleting(rule) },
                    ]}
                    label={`More for ${rule.Name}`}
                  />
                </div>
              </div>
            );
          }}
        />
      )}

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
