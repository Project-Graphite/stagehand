import { Banner, Button, Dialog, IconButton, SegmentedControl, Select, TextField, TimePicker } from '@project-graphite/ui';
import { useEffect, useState } from 'react';
import { host, type ActionType, type AutomationRule, type RuleAction, type RuleTrigger, type TriggerType } from '../bridge.ts';
import { actionChoices, channelOf, newAction, newTrigger, triggerChoices, type Context } from '../rules.ts';
import { useStore } from '../store.tsx';
import { Range, Swatches } from './Controls.tsx';

const minuteChoices = [1, 5, 10, 15, 30, 60];
const gpuChoices = [70, 75, 80, 85, 90];

function numberOptions(choices: number[], current: number, unit: string) {
  return [...new Set([...choices, current])].sort((a, b) => a - b).map((value) => ({ value: String(value), label: `${value} ${unit}` }));
}

function TriggerParameters({ trigger, apps, onChange }: { trigger: RuleTrigger; apps: string[]; onChange: (patch: Partial<RuleTrigger>) => void }) {
  switch (trigger.Type) {
    case 'time':
      return (
        <div className="flex flex-wrap items-center gap-3">
          <TimePicker size="small" aria-label="From" onChange={(Start) => onChange({ Start })} step={30} value={trigger.Start} />
          <span className="text-small text-muted">to</span>
          <TimePicker size="small" aria-label="Until" onChange={(End) => onChange({ End })} step={30} value={trigger.End} />
        </div>
      );
    case 'appRunning':
    case 'appFocused':
      return (
        <>
          <TextField label="Program name" list="running-apps" onChange={(event) => onChange({ App: event.target.value })} placeholder="Pick a running program or type its name" value={trigger.App} />
          <datalist id="running-apps">
            {apps.map((app) => (
              <option key={app} value={app} />
            ))}
          </datalist>
        </>
      );
    case 'idle':
      return <Select size="small" aria-label="Idle for" onChange={(value) => onChange({ Number: Number(value) })} options={numberOptions(minuteChoices, trigger.Number, 'min')} value={String(trigger.Number)} />;
    case 'gpuHot':
      return <Select size="small" aria-label="GPU limit" onChange={(value) => onChange({ Number: Number(value) })} options={numberOptions(gpuChoices, trigger.Number, '°C')} value={String(trigger.Number)} />;
    default:
      return null;
  }
}

function ActionParameters({ action, context, onChange }: { action: RuleAction; context: Context; onChange: (value: string) => void }) {
  switch (action.Type) {
    case 'scene':
      return <Select size="small" aria-label="Scene" onChange={onChange} options={context.scenes.map((scene) => ({ value: scene.Id, label: scene.Name }))} placeholder="Pick a scene" value={action.Value} />;
    case 'profile':
      return <Select size="small" aria-label="Lighting profile" onChange={onChange} options={(context.library?.profiles ?? []).map((profile) => ({ value: profile.Id, label: profile.Name }))} placeholder="Pick a profile" value={action.Value} />;
    case 'theme':
      return <Select size="small" aria-label="Theme" onChange={onChange} options={(context.library?.themes ?? []).map((theme) => ({ value: theme.Id, label: theme.Name }))} placeholder="Pick a theme" value={action.Value} />;
    case 'colour':
      return <Swatches onChange={onChange} value={action.Value} />;
    case 'volume':
      return <Range format={(value) => `${value}%`} label="Volume" max={100} min={0} onChange={(value) => onChange(String(value))} step={5} value={Number(action.Value)} />;
    default:
      return null;
  }
}

function Step({ select, onRemove, removeLabel, children }: { select: React.ReactNode; onRemove?: () => void; removeLabel: string; children: React.ReactNode }) {
  return (
    <div className="grid gap-3 rounded-(--radius-panel) border border-line p-3">
      <div className="flex items-center gap-2">
        <div className="min-w-0 flex-1">{select}</div>
        {onRemove && <IconButton icon="x" label={removeLabel} onClick={onRemove} />}
      </div>
      {children}
    </div>
  );
}

export function RuleEditor({ rule, onClose, onSaved }: { rule: AutomationRule; onClose: () => void; onSaved: (rules: AutomationRule[]) => void }) {
  const { settings, lighting } = useStore();
  const [draft, setDraft] = useState(rule);
  const [apps, setApps] = useState<string[]>([]);
  const [error, setError] = useState('');
  const context: Context = { scenes: settings.Scenes, library: lighting };

  useEffect(() => void host.call('apps.running').then(setApps), []);

  const setTrigger = (index: number, patch: Partial<RuleTrigger>) => setDraft({ ...draft, Triggers: draft.Triggers.map((trigger, at) => (at === index ? { ...trigger, ...patch } : trigger)) });
  const setAction = (index: number, next: RuleAction) => setDraft({ ...draft, Actions: draft.Actions.map((action, at) => (at === index ? next : action)) });
  const usedChannels = (except: number) => new Set(draft.Actions.filter((_, at) => at !== except).map((action) => channelOf(action.Type)));
  const freeActions = (except: number) => actionChoices.filter((choice) => !usedChannels(except).has(choice.channel));

  const save = async () => {
    try {
      onSaved(await host.call('rules.save', { rule: draft }));
      onClose();
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  return (
    <Dialog onClose={onClose} title={rule.Id ? 'Edit rule' : 'New rule'}>
      <div className="mt-5 grid gap-6">
        <TextField autoFocus label="Name" onChange={(event) => setDraft({ ...draft, Name: event.target.value })} value={draft.Name} />

        <section className="grid gap-3">
          <p className="text-body text-ink">When</p>
          {draft.Triggers.length > 1 && (
            <SegmentedControl<'All' | 'Any'>
              label="Match"
              onChange={(Match) => setDraft({ ...draft, Match })}
              options={[
                { value: 'All', label: 'All of these' },
                { value: 'Any', label: 'Any of these' },
              ]}
              value={draft.Match}
            />
          )}
          {draft.Triggers.map((trigger, index) => (
            <Step
              key={index}
              onRemove={draft.Triggers.length > 1 ? () => setDraft({ ...draft, Triggers: draft.Triggers.filter((_, at) => at !== index) }) : undefined}
              removeLabel="Remove trigger"
              select={<Select<TriggerType> size="small" aria-label="Trigger" onChange={(Type) => setTrigger(index, newTrigger(Type))} options={triggerChoices} value={trigger.Type} />}
            >
              <TriggerParameters apps={apps} onChange={(patch) => setTrigger(index, patch)} trigger={trigger} />
            </Step>
          ))}
          <Select<TriggerType> size="small" aria-label="Add a trigger" onChange={(Type) => setDraft({ ...draft, Triggers: [...draft.Triggers, newTrigger(Type)] })} options={triggerChoices} placeholder="Add another trigger" value="" />
        </section>

        <section className="grid gap-3">
          <p className="text-body text-ink">Then</p>
          {draft.Actions.map((action, index) => (
            <Step
              key={index}
              onRemove={() => setDraft({ ...draft, Actions: draft.Actions.filter((_, at) => at !== index) })}
              removeLabel="Remove action"
              select={<Select<ActionType> size="small" aria-label="Action" onChange={(Type) => setAction(index, newAction(Type, context))} options={freeActions(index)} value={action.Type} />}
            >
              <ActionParameters action={action} context={context} onChange={(Value) => setAction(index, { ...action, Value })} />
            </Step>
          ))}
          {freeActions(-1).length > 0 && (
            <Select<ActionType> size="small" aria-label="Add an action" onChange={(Type) => setDraft({ ...draft, Actions: [...draft.Actions, newAction(Type, context)] })} options={freeActions(-1)} placeholder="Add an action" value="" />
          )}
          <p className="text-small text-muted">While the rule is active these hold. When it ends, everything goes back to what would show without it. A rule higher in the list wins when two rules want different things.</p>
        </section>

        {draft.Actions.some((action) => action.Type === 'theme') && (
          <Banner tone="warning">
            A theme that changes the case screen's mode makes every monitor blink once. Stagehand waits at least 2 minutes between theme changes and puts your earlier theme back when the rule ends.
          </Banner>
        )}
        {error && <Banner tone="danger">{error}</Banner>}

        <div className="flex justify-end gap-3">
          <Button onClick={onClose}>Cancel</Button>
          <Button onClick={save} variant="primary">
            Save
          </Button>
        </div>
      </div>
    </Dialog>
  );
}
