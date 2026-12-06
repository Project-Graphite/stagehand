import { Badge, Banner, Button, Checkbox, ColorSwatches, IconButton, Kbd, Note, OptionGrid, OptionTile, Row, Section, SegmentedControl, Select, TextField, Toggle } from '../components/ui/index.ts';
import { useEffect, useState } from 'react';
import { host, type KeyboardLight, type KeyboardState } from '../bridge.ts';
import { CorrectionRows, isCorrected, noCorrection, Range } from '../components/Controls.tsx';
import { ShowcaseControls, useShowcase } from '../components/EffectShowcase.tsx';
import { chunkMacro, keyOptions, modifiers, parseMacros, pressSteps, serializeMacros, typeable, type Macro, type MacroStep } from '../macros.ts';
import { ledColours } from '../palettes.ts';
import { useStore } from '../store.tsx';

const lightModes: { value: KeyboardLight['Mode']; label: string }[] = [
  { value: 'Off', label: 'Leave alone' },
  { value: 'Own', label: 'Own lighting' },
  { value: 'Case', label: 'Follow the case' },
];

const modeNotes: Record<KeyboardLight['Mode'], string> = {
  Off: "Stagehand doesn't touch the keyboard's lighting.",
  Own: 'Saved into the keyboard two seconds after your last change, so it stays without Stagehand.',
  Case: 'A live colour that is never saved. Switching away or quitting Stagehand puts the keyboard back how it was.',
};

const effectName = (effect: number) => (effect === 0 ? 'Off' : effect === 1 ? 'Solid colour' : `Effect ${effect}`);
const previewSeconds = 4;

function KeyboardEffects({ highestEffect, light, onChoose }: { highestEffect: number; light: KeyboardLight; onChoose: (effect: number) => void }) {
  const effects = Array.from({ length: highestEffect }, (_, index) => index + 1);
  const showcase = useShowcase(effects, previewSeconds, (effect) => host.call('keyboard.preview', { effect }), () => host.call('keyboard.preview', { effect: light.Effect }));
  const shown = showcase.playing ?? light.Effect;

  return (
    <>
      <div className="panel-row grid gap-3">
        <p className="text-body">Effect</p>
        <OptionGrid min="6.5rem">
          {[0, ...effects].map((effect) => (
            <OptionTile
              key={effect}
              label={effectName(effect)}
              onSelect={async () => {
                await showcase.stop();
                onChoose(effect);
              }}
              selected={effect === shown}
            >
              <span className="grid h-9 place-items-center rounded-md font-mono text-body text-ink" style={{ background: effect === 0 ? '#0b0c0f' : `color-mix(in srgb, ${light.Colour} 35%, #0b0c0f)` }}>
                {effect}
              </span>
            </OptionTile>
          ))}
        </OptionGrid>
      </div>
      <ShowcaseControls describe={effectName} items={effects} seconds={previewSeconds} showcase={showcase} />
    </>
  );
}

function KeyboardLighting({ highestEffect }: { highestEffect: number }) {
  const { settings, update } = useStore();
  const light = settings.KeyboardLight;
  const set = (patch: Partial<KeyboardLight>) => update({ KeyboardLight: { ...light, ...patch } });

  return (
    <Section
      title="Keyboard lighting"
      description={modeNotes[light.Mode]}
      action={
        light.Mode !== 'Off' && (
          <Button disabled={!isCorrected(light)} onClick={() => set(noCorrection)} size="small" variant="text">
            Reset correction
          </Button>
        )
      }
    >
      <Row label="Lighting">
        <SegmentedControl label="Keyboard lighting" onChange={(Mode) => set({ Mode })} options={lightModes} value={light.Mode} />
      </Row>
      {light.Mode === 'Own' && (
        <>
          <KeyboardEffects highestEffect={highestEffect} light={light} onChoose={(Effect) => set({ Effect })} />
          <Row hint="For the effects that take a colour." label="Colour">
            <ColorSwatches colors={ledColours} label="Keyboard colour" onChange={(Colour) => set({ Colour })} value={light.Colour} />
          </Row>
          <Row label="Speed">
            <Range format={(value) => `${value}%`} label="Keyboard effect speed" max={100} min={0} onChange={(Speed) => set({ Speed })} step={5} value={light.Speed} />
          </Row>
        </>
      )}
      {light.Mode === 'Case' && (
        <>
          <Toggle checked={light.FollowGlitch} description="Flashes and strobes land on the keyboard with the case." label="Follow the glitch effect" onChange={(FollowGlitch) => set({ FollowGlitch })} />
          <Toggle checked={light.FollowMusic} description="Pulses to the beat in the music sync colour." label="Follow music sync" onChange={(FollowMusic) => set({ FollowMusic })} />
          <Toggle checked={light.OffWithCase} description="Goes dark with the lights shortcut and the sleep timer." label="Turn off with the case lights" onChange={(OffWithCase) => set({ OffWithCase })} />
        </>
      )}
      {light.Mode !== 'Off' && (
        <>
          <Row label="Brightness">
            <Range format={(value) => `${value}%`} label="Keyboard brightness" max={100} min={0} onChange={(Brightness) => set({ Brightness })} step={5} value={light.Brightness} />
          </Row>
          <CorrectionRows device="Keyboard" light={light} onChange={set} />
          <Note>Only white and pale colours are corrected, so the red switches' warm tint goes away while full colours stay true.</Note>
        </>
      )}
    </Section>
  );
}

function MacroEditor({ onAdd, onClear }: { onAdd: (steps: MacroStep[]) => void; onClear: () => void }) {
  const [text, setText] = useState('');
  const [key, setKey] = useState('');
  const [held, setHeld] = useState<number[]>([]);
  const [delay, setDelay] = useState(100);

  return (
    <div className="panel-row grid gap-3">
      <div className="flex flex-wrap items-center gap-2">
        <TextField aria-label="Text to type" className="w-72" error={typeable(text) ? undefined : 'Only English letters, digits and symbols can be typed.'} onChange={(event) => setText(event.target.value)} placeholder="Text to type" size="small" value={text} />
        <Button
          disabled={!text || !typeable(text)}
          icon="type"
          onClick={() => {
            onAdd([{ kind: 'text', text }]);
            setText('');
          }}
          size="small"
        >
          Type
        </Button>
      </div>
      <div className="flex flex-wrap items-center gap-3">
        {modifiers.map((modifier) => (
          <Checkbox checked={held.includes(modifier.key)} key={modifier.key} label={modifier.label} onChange={(on) => setHeld(on ? [...held, modifier.key] : held.filter((other) => other !== modifier.key))} />
        ))}
        <Select aria-label="Key" className="w-44" onChange={setKey} options={keyOptions} placeholder="Key" searchable size="small" value={key} />
        <Button
          disabled={!key}
          icon="plus"
          onClick={() => {
            onAdd(pressSteps(Number(key), held));
            setKey('');
            setHeld([]);
          }}
          size="small"
        >
          Press
        </Button>
      </div>
      <div className="flex flex-wrap items-center gap-2">
        <TextField aria-label="Pause in milliseconds" className="w-28" max={60000} min={1} onChange={(event) => setDelay(Math.round(Number(event.target.value)))} size="small" type="number" value={delay} />
        <Button disabled={!(delay >= 1 && delay <= 60000)} icon="clock" onClick={() => onAdd([{ kind: 'delay', ms: delay }])} size="small">
          Wait
        </Button>
        <span className="grow" />
        <Button icon="trash" onClick={onClear} size="small" variant="text">
          Clear macro
        </Button>
      </div>
    </div>
  );
}

function MacroRow({ index, steps, open, onToggle, onChange }: { index: number; steps: Macro; open: boolean; onToggle: () => void; onChange: (steps: Macro) => void }) {
  return (
    <>
      <Row hint={steps.length === 0 ? 'Empty' : undefined} label={`M${index}`}>
        <div className="flex flex-wrap items-center justify-end gap-1.5">
          {chunkMacro(steps).map((chunk) => (
            <span className="inline-flex items-center gap-0.5" key={chunk.start}>
              {chunk.kind === 'keys' ? <Kbd>{chunk.label}</Kbd> : chunk.kind === 'text' ? <span className="font-mono text-small text-ink">“{chunk.label}”</span> : <Badge>{chunk.label}</Badge>}
              {open && <IconButton icon="x" label={`Remove ${chunk.label}`} onClick={() => onChange([...steps.slice(0, chunk.start), ...steps.slice(chunk.end)])} size="small" />}
            </span>
          ))}
          <Button icon={open ? 'check' : 'edit'} onClick={onToggle} size="small" variant="text">
            {open ? 'Done' : 'Edit'}
          </Button>
        </div>
      </Row>
      {open && <MacroEditor onAdd={(added) => onChange([...steps, ...added])} onClear={() => onChange([])} />}
    </>
  );
}

function Macros({ state }: { state: KeyboardState }) {
  const [saved, setSaved] = useState(() => parseMacros(state.macros, state.macroCount));
  const [macros, setMacros] = useState(saved);
  const [open, setOpen] = useState<number | null>(null);
  const [error, setError] = useState('');
  const changed = JSON.stringify(macros) !== JSON.stringify(saved);

  const save = async () => {
    setError('');
    try {
      const written = parseMacros(await host.call('keyboard.macros.save', { macros: serializeMacros(macros) }), state.macroCount);
      setSaved(written);
      setMacros(written);
      setOpen(null);
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  return (
    <Section
      title="Macros"
      description="A macro plays when you press the key it is assigned to in VIA (M0 to M15). Edits stay here until you save them to the keyboard."
      action={
        <div className="flex gap-2">
          <Button disabled={!changed} onClick={() => setMacros(saved)} size="small" variant="text">
            Undo changes
          </Button>
          <Button disabled={!changed} onClick={save} size="small" variant="primary">
            Save to keyboard
          </Button>
        </div>
      }
    >
      {error && <Banner tone="danger">{error}</Banner>}
      {macros.map((steps, index) => (
        <MacroRow index={index} key={index} onChange={(next) => setMacros(macros.map((other, at) => (at === index ? next : other)))} onToggle={() => setOpen(open === index ? null : index)} open={open === index} steps={steps} />
      ))}
      <Note>Close VIA before saving, so the two apps don't write to the keyboard at once.</Note>
    </Section>
  );
}

export function KeyboardSettings() {
  const [state, setState] = useState<KeyboardState | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    host.call('keyboard.get').then(setState, (failure: Error) => setError(failure.message));
  }, []);

  if (error) return <Banner tone="danger">{error}</Banner>;
  if (!state) return null;
  return (
    <>
      <KeyboardLighting highestEffect={state.highestEffect} />
      <Macros state={state} />
    </>
  );
}
