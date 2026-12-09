import { Banner, Button, Dialog, Icon, IconButton, OptionGrid, SegmentedControl, Select, TextField, TimePicker, type IconName } from '../../../shared/components/ui/index.ts';
import { useEffect, useState, type ReactNode } from 'react';
import { host, type ActionType, type AutomationRule, type RuleAction, type RuleTrigger, type ThemeKeyboard, type ThemeMic, type TriggerType } from '../../../shared/bridge/bridge.ts';
import { actionChoices, channelOf, newAction, newTrigger, triggerChoices, type Context } from '../utils/rules.ts';
import { useLive, useStore } from '../../../shared/store/store.tsx';
import { Range, Swatches } from '../../../shared/components/Controls.tsx';
import { KeyboardLookFields, MicLookFields } from '../../../shared/components/DeviceLooks.tsx';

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
      return (
        <div className="flex items-center gap-2 text-small text-muted">
          Idle for
          <Select size="small" aria-label="Idle for" onChange={(value) => onChange({ Number: Number(value) })} options={numberOptions(minuteChoices, trigger.Number, 'min')} value={String(trigger.Number)} />
        </div>
      );
    case 'gpuHot':
      return (
        <div className="flex items-center gap-2 text-small text-muted">
          Above
          <Select size="small" aria-label="GPU limit" onChange={(value) => onChange({ Number: Number(value) })} options={numberOptions(gpuChoices, trigger.Number, '°C')} value={String(trigger.Number)} />
        </div>
      );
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
    case 'keyboardEffect':
      return <KeyboardLookFields look={JSON.parse(action.Value) as ThemeKeyboard} onChange={(look) => onChange(JSON.stringify(look))} />;
    case 'micMode':
      return <MicLookFields look={JSON.parse(action.Value) as ThemeMic} onChange={(look) => onChange(JSON.stringify(look))} />;
    default:
      return null;
  }
}

function TypeGrid<T extends string>({ choices, onPick, taken }: { choices: { value: T; label: string; icon: IconName }[]; onPick: (value: T) => void; taken?: (value: T) => boolean }) {
  return (
    <OptionGrid min="10rem">
      {choices.map((choice) => (
        <button className="tile disabled:cursor-not-allowed disabled:opacity-45" disabled={taken?.(choice.value)} key={choice.value} onClick={() => onPick(choice.value)} type="button">
          <Icon className="text-muted" name={choice.icon} size={18} />
          <span className="text-small">{choice.label}</span>
        </button>
      ))}
    </OptionGrid>
  );
}

function Step({ icon, title, onRemove, removeLabel, picker, children }: { icon: IconName; title: string; onRemove?: () => void; removeLabel: string; picker: (done: () => void) => ReactNode; children?: ReactNode }) {
  const [changing, setChanging] = useState(false);
  return (
    <div className="grid gap-3 rounded-(--radius-panel) border border-line bg-surface p-3">
      <div className="flex items-center gap-3">
        <span className="grid size-8 shrink-0 place-items-center rounded-(--radius-field) bg-raised text-muted">
          <Icon name={icon} size={16} />
        </span>
        <p className="min-w-0 flex-1 text-body">{title}</p>
        <Button onClick={() => setChanging(!changing)} size="small" variant="text">
          {changing ? 'Keep' : 'Change'}
        </Button>
        {onRemove && <IconButton icon="x" label={removeLabel} onClick={onRemove} size="small" />}
      </div>
      {changing ? picker(() => setChanging(false)) : children}
    </div>
  );
}

function Adder({ label, children }: { label: string; children: (done: () => void) => ReactNode }) {
  const [open, setOpen] = useState(false);
  return (
    <div className="grid gap-3">
      <div>
        <Button icon={open ? 'x' : 'plus'} onClick={() => setOpen(!open)} size="small" variant="secondary">
          {open ? 'Cancel' : label}
        </Button>
      </div>
      {open && children(() => setOpen(false))}
    </div>
  );
}

export function RuleEditor({ rule, onClose, onSaved }: { rule: AutomationRule; onClose: () => void; onSaved: (rules: AutomationRule[]) => void }) {
  const { settings } = useStore();
  const { lighting } = useLive();
  const [draft, setDraft] = useState(rule);
  const [apps, setApps] = useState<string[]>([]);
  const [error, setError] = useState('');
  const context: Context = { scenes: settings.Scenes, library: lighting };

  useEffect(() => void host.call('apps.running').then(setApps), []);

  const setTrigger = (index: number, patch: Partial<RuleTrigger>) => setDraft({ ...draft, Triggers: draft.Triggers.map((trigger, at) => (at === index ? { ...trigger, ...patch } : trigger)) });
  const setAction = (index: number, next: RuleAction) => setDraft({ ...draft, Actions: draft.Actions.map((action, at) => (at === index ? next : action)) });
  const channelTaken = (except: number) => (type: ActionType) => draft.Actions.some((action, at) => at !== except && channelOf(action.Type) === channelOf(type));

  const save = async () => {
    try {
      onSaved(await host.call('rules.save', { rule: draft }));
      onClose();
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  return (
    <Dialog onClose={onClose} title={rule.Id ? 'Edit rule' : 'New rule'} width="42rem">
      <div className="mt-5 grid gap-6">
        <TextField autoFocus label="Name" onChange={(event) => setDraft({ ...draft, Name: event.target.value })} value={draft.Name} />

        <section className="grid gap-3">
          <p className="text-h3">When</p>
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
          {draft.Triggers.map((trigger, index) => {
            const choice = triggerChoices.find((candidate) => candidate.value === trigger.Type)!;
            return (
              <Step
                icon={choice.icon}
                key={index}
                onRemove={draft.Triggers.length > 1 ? () => setDraft({ ...draft, Triggers: draft.Triggers.filter((_, at) => at !== index) }) : undefined}
                picker={(done) => (
                  <TypeGrid<TriggerType>
                    choices={triggerChoices}
                    onPick={(Type) => {
                      setTrigger(index, newTrigger(Type));
                      done();
                    }}
                  />
                )}
                removeLabel="Remove condition"
                title={choice.label}
              >
                <TriggerParameters apps={apps} onChange={(patch) => setTrigger(index, patch)} trigger={trigger} />
              </Step>
            );
          })}
          <Adder label="Add another condition">
            {(done) => (
              <TypeGrid<TriggerType>
                choices={triggerChoices}
                onPick={(Type) => {
                  setDraft({ ...draft, Triggers: [...draft.Triggers, newTrigger(Type)] });
                  done();
                }}
              />
            )}
          </Adder>
        </section>

        <section className="grid gap-3">
          <p className="text-h3">Then</p>
          {draft.Actions.map((action, index) => {
            const choice = actionChoices.find((candidate) => candidate.value === action.Type)!;
            return (
              <Step
                icon={choice.icon}
                key={index}
                onRemove={() => setDraft({ ...draft, Actions: draft.Actions.filter((_, at) => at !== index) })}
                picker={(done) => (
                  <TypeGrid<ActionType>
                    choices={actionChoices}
                    onPick={(Type) => {
                      setAction(index, newAction(Type, context));
                      done();
                    }}
                    taken={channelTaken(index)}
                  />
                )}
                removeLabel="Remove action"
                title={choice.label}
              >
                <ActionParameters action={action} context={context} onChange={(Value) => setAction(index, { ...action, Value })} />
              </Step>
            );
          })}
          {actionChoices.some((choice) => !channelTaken(-1)(choice.value)) && (
            <Adder label="Add an action">
              {(done) => (
                <TypeGrid<ActionType>
                  choices={actionChoices}
                  onPick={(Type) => {
                    setDraft({ ...draft, Actions: [...draft.Actions, newAction(Type, context)] });
                    done();
                  }}
                  taken={channelTaken(-1)}
                />
              )}
            </Adder>
          )}
          <p className="text-small text-muted">While the rule is active these hold. When it ends, everything goes back to what would show without it. A rule higher in the list wins when two rules want different things. Each part of the rig can only be set once, so some actions are greyed out. A keyboard or mic action overrides it while the rule runs and hands it back afterwards.</p>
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
