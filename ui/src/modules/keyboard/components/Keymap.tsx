import { Banner, Button, Checkbox, Note, Section, SegmentedControl, Select, TabPanel, Tabs, TextField, Toggle } from '../../../shared/components/ui/index.ts';
import { memo, useEffect, useMemo, useState } from 'react';
import { host, type KeyboardState } from '../../../shared/bridge/bridge.ts';
import { keycodeGroups, keycodeLabel, keycodeTitle, modifierBits, rightHand } from '../utils/keycodes.ts';
import { keyOptions } from '../utils/macros.ts';

const columns = 15;
const boardWidth = 16;
const boardHeight = 6.25;

type KeySpec = number | [column: number, width: number, gap?: number];

const rowSpecs: KeySpec[][] = [
  [0, [1, 1, 0.25], 2, 3, 4, [5, 1, 0.25], 6, 7, 8, [9, 1, 0.25], 10, 11, 12, [13, 1, 0.25], 14],
  [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, [13, 2], 14],
  [[0, 1.5], 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, [13, 1.5], 14],
  [[0, 1.75], 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, [13, 2.25]],
  [[0, 2.25], 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, [12, 1.75], 13],
  [[0, 1.25], [1, 1.25], [2, 1.25], [6, 6.25], [10, 1.25], [11, 1.25], [12, 1, 0.5], 13, 14],
];

const knob = { row: 0, column: 14 };

const boardKeys = rowSpecs.flatMap((specs, row) => {
  let x = 0;
  return specs.map((spec) => {
    const [column, width, gap = 0] = typeof spec === 'number' ? [spec, 1] : spec;
    x += gap;
    const key = { row, column, x, y: row === 0 ? 0 : row + 0.25, width };
    x += width;
    return key;
  });
});

type Target = { kind: 'key'; row: number; column: number } | { kind: 'knob'; clockwise: boolean };

const sameTarget = (a: Target | null, b: Target) => JSON.stringify(a) === JSON.stringify(b);

const Board = memo(function Board({ codes, target, pressed, seen, onSelect }: { codes: number[]; target: Target | null; pressed: boolean[] | null; seen: Set<number>; onSelect: (target: Target) => void }) {
  return (
    <div className="relative w-full" style={{ aspectRatio: `${boardWidth} / ${boardHeight}` }}>
      {boardKeys.map(({ row, column, x, y, width }) => {
        const index = row * columns + column;
        const code = codes[index] ?? 0;
        const here: Target = { kind: 'key', row, column };
        const down = pressed?.[index];
        const tone = down ? 'border-live bg-live/25 text-ink' : seen.has(index) ? 'border-live/60 bg-raised text-ink' : sameTarget(target, here) ? 'border-accent bg-accent/15 text-ink' : 'border-line bg-raised text-ink hover:bg-hover';
        return (
          <button
            aria-label={`Row ${row + 1}, key ${column + 1}: ${keycodeTitle(code) || 'nothing'}`}
            className={`absolute grid place-items-center overflow-hidden border p-0.5 text-center text-[11px] leading-tight ${row === knob.row && column === knob.column ? 'rounded-full' : 'rounded-md'} ${tone} ${code === 1 ? 'text-faint' : ''}`}
            key={index}
            onClick={() => onSelect(here)}
            style={{ left: `calc(${(x / boardWidth) * 100}% + 2px)`, top: `calc(${(y / boardHeight) * 100}% + 2px)`, width: `calc(${(width / boardWidth) * 100}% - 4px)`, height: `calc(${(1 / boardHeight) * 100}% - 4px)` }}
            title={keycodeTitle(code)}
            type="button"
          >
            {keycodeLabel(code)}
          </button>
        );
      })}
    </div>
  );
});

const buildKinds = [
  { value: 'combo', label: 'Combo' },
  { value: 'modTap', label: 'Hold for modifier' },
  { value: 'layerTap', label: 'Hold for layer' },
  { value: 'oneShot', label: 'One-shot modifier' },
  { value: 'layerMod', label: 'Layer with modifier' },
] as const;

type BuildKind = (typeof buildKinds)[number]['value'];

function Builder({ layers, onAssign }: { layers: number; onAssign: (code: number) => void }) {
  const [kind, setKind] = useState<BuildKind>('combo');
  const [mods, setMods] = useState(0);
  const [key, setKey] = useState('');
  const [layer, setLayer] = useState('1');
  const [raw, setRaw] = useState('');
  const needsKey = kind === 'combo' || kind === 'modTap' || kind === 'layerTap';
  const needsMods = kind !== 'layerTap';
  const layerOptions = Array.from({ length: layers }, (_, index) => ({ value: String(index), label: `Layer ${index}` }));
  const modBits = mods & 0x1f;
  const built =
    kind === 'combo' ? (modBits << 8) | Number(key)
    : kind === 'modTap' ? 0x2000 | (modBits << 8) | Number(key)
    : kind === 'layerTap' ? 0x4000 | (Number(layer) << 8) | Number(key)
    : kind === 'oneShot' ? 0x52a0 | modBits
    : 0x5000 | (Number(layer) << 5) | modBits;
  const ready = (!needsKey || key !== '') && (!needsMods || (mods & 0xf) !== 0);
  const rawCode = /^(0x)?[0-9a-f]{1,4}$/i.test(raw.trim()) ? parseInt(raw.trim().replace(/^0x/i, ''), 16) : null;

  return (
    <div className="grid gap-3">
      <SegmentedControl label="Kind of key" onChange={setKind} options={[...buildKinds]} value={kind} />
      {needsMods && (
        <div className="flex flex-wrap items-center gap-3">
          {modifierBits.map(({ bit, label }) => (
            <Checkbox checked={(mods & bit) !== 0} key={bit} label={label} onChange={(on) => setMods(on ? mods | bit : mods & ~bit)} />
          ))}
          <Checkbox checked={(mods & rightHand) !== 0} label="Right-hand" onChange={(on) => setMods(on ? mods | rightHand : mods & ~rightHand)} />
        </div>
      )}
      <div className="flex flex-wrap items-center gap-2">
        {(kind === 'layerTap' || kind === 'layerMod') && <Select aria-label="Layer" className="w-32" onChange={setLayer} options={layerOptions} size="small" value={layer} />}
        {needsKey && <Select aria-label="Key" className="w-44" onChange={setKey} options={keyOptions} placeholder={kind === 'combo' ? 'Key' : 'Key when tapped'} searchable size="small" value={key} />}
        <Button disabled={!ready} onClick={() => onAssign(built)} size="small" variant="primary">
          Assign {ready ? keycodeLabel(built) : ''}
        </Button>
      </div>
      <div className="flex flex-wrap items-center gap-2">
        <TextField aria-label="Keycode in hex" className="w-32" onChange={(event) => setRaw(event.target.value)} placeholder="0x0000" size="small" value={raw} />
        <Button disabled={rawCode === null} onClick={() => rawCode !== null && onAssign(rawCode)} size="small">
          Assign keycode
        </Button>
        {rawCode !== null && <span className="text-small text-muted">{keycodeTitle(rawCode)}</span>}
      </div>
    </div>
  );
}

function Picker({ layers, macroCount, current, onAssign }: { layers: number; macroCount: number; current: number; onAssign: (code: number) => void }) {
  const groups = keycodeGroups(layers, macroCount);
  const [tab, setTab] = useState('basic');
  const group = groups.find(({ id }) => id === tab);

  return (
    <div className="panel-row grid gap-3">
      <Tabs id="keycodes" label="Keycodes" onChange={setTab} tabs={[...groups.map(({ id, label }) => ({ value: id, label })), { value: 'build', label: 'Build' }]} value={tab} />
      <TabPanel id="keycodes" value={tab}>
        {group ? (
          <div className="grid gap-1.5" style={{ gridTemplateColumns: 'repeat(auto-fill, minmax(5.5rem, 1fr))' }}>
            {group.codes.map((code) => (
              <button
                aria-pressed={code === current}
                className="min-h-9 rounded-md border border-line bg-raised px-1.5 py-1 text-[12px] leading-tight text-ink hover:bg-hover aria-pressed:border-accent aria-pressed:bg-accent/15"
                key={code}
                onClick={() => onAssign(code)}
                title={keycodeTitle(code)}
                type="button"
              >
                {code === 0 ? 'None' : code === 1 ? '▽ Pass-through' : keycodeLabel(code)}
              </button>
            ))}
          </div>
        ) : (
          <Builder layers={layers} onAssign={onAssign} />
        )}
      </TabPanel>
    </div>
  );
}

function useKeyTester(on: boolean) {
  const [pressed, setPressed] = useState<boolean[] | null>(null);
  const [seen, setSeen] = useState(new Set<number>());
  const [error, setError] = useState('');

  useEffect(() => {
    if (!on) {
      setPressed(null);
      setSeen(new Set());
      return;
    }
    let live = true;
    const poll = async () => {
      let delay = 80;
      try {
        const next = await host.call('keyboard.pressed');
        if (!live) return;
        setPressed((before) => (before && before.length === next.length && before.every((down, index) => down === next[index]) ? before : next));
        setSeen((before) => (next.some((down, index) => down && !before.has(index)) ? new Set([...before, ...next.flatMap((down, index) => (down ? [index] : []))]) : before));
        setError('');
      } catch (failure) {
        delay = 500;
        if (live) setError((failure as Error).message);
      }
      if (live) setTimeout(poll, delay);
    };
    poll();
    return () => void (live = false);
  }, [on]);

  return { pressed, seen, error };
}

export function Keymap({ state, onRestored }: { state: KeyboardState; onRestored: (state: KeyboardState) => void }) {
  const [keymap, setKeymap] = useState(state.keymap);
  const [encoders, setEncoders] = useState(state.encoders);
  const [layer, setLayer] = useState(0);
  const [target, setTarget] = useState<Target | null>(null);
  const [testing, setTesting] = useState(false);
  const [error, setError] = useState('');
  const tester = useKeyTester(testing);
  const layerSize = keymap.length / state.layers;
  const codes = useMemo(() => keymap.slice(layer * layerSize, (layer + 1) * layerSize), [keymap, layer, layerSize]);
  const knobAt = (clockwise: boolean) => layer * 2 + (clockwise ? 1 : 0);
  const current = !target ? 0 : target.kind === 'key' ? (codes[target.row * columns + target.column] ?? 0) : (encoders?.[knobAt(target.clockwise)] ?? 0);

  const assign = async (code: number) => {
    if (!target) return;
    setError('');
    try {
      if (target.kind === 'key') {
        const written = await host.call('keyboard.key.set', { layer, row: target.row, column: target.column, keycode: code });
        setKeymap(keymap.map((old, index) => (index === layer * layerSize + target.row * columns + target.column ? written : old)));
      } else if (encoders) {
        const written = await host.call('keyboard.encoder.set', { layer, encoder: 0, clockwise: target.clockwise, keycode: code });
        setEncoders(encoders.map((old, index) => (index === knobAt(target.clockwise) ? written : old)));
      }
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  const restore = async () => {
    setError('');
    try {
      const restored = await host.call('keyboard.backup.load');
      if (restored) onRestored(restored);
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  const backUp = async () => {
    setError('');
    try {
      await host.call('keyboard.backup.save');
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  return (
    <Section
      title="Keymap"
      description="Click a key, then choose what it does. Each change is written to the keyboard straight away, like VIA."
      action={
        <div className="flex gap-2">
          <Button onClick={backUp} size="small" variant="text">
            Back up…
          </Button>
          <Button onClick={restore} size="small" variant="text">
            Restore…
          </Button>
        </div>
      }
    >
      {error && <Banner tone="danger">{error}</Banner>}
      <div className="panel-row grid gap-3">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <SegmentedControl label="Layer" onChange={(value) => setLayer(Number(value))} options={Array.from({ length: state.layers }, (_, index) => ({ value: String(index), label: `Layer ${index}` }))} value={String(layer)} />
          {encoders && (
            <div className="flex items-center gap-2">
              <span className="text-small text-muted">Knob</span>
              {[false, true].map((clockwise) => (
                <button
                  aria-pressed={sameTarget(target, { kind: 'knob', clockwise })}
                  className="rounded-md border border-line bg-raised px-2 py-1 text-small text-ink hover:bg-hover aria-pressed:border-accent aria-pressed:bg-accent/15"
                  key={String(clockwise)}
                  onClick={() => setTarget({ kind: 'knob', clockwise })}
                  title={keycodeTitle(encoders[knobAt(clockwise)] ?? 0)}
                  type="button"
                >
                  {clockwise ? 'Turn right' : 'Turn left'}: {keycodeLabel(encoders[knobAt(clockwise)] ?? 0) || 'nothing'}
                </button>
              ))}
            </div>
          )}
        </div>
        <Board codes={codes} onSelect={setTarget} pressed={tester.pressed} seen={tester.seen} target={target} />
      </div>
      {target && <Picker current={current} layers={state.layers} macroCount={state.macroCount} onAssign={assign} />}
      <Toggle checked={testing} description="Lights up each key as you press it, read straight from the keyboard's switches. Keys you have tested stay marked." label="Key tester" onChange={setTesting} />
      {tester.error && <Banner tone="danger">{tester.error}</Banner>}
      <Note>Stagehand leaves out the bootloader and EEPROM reset keys. Close VIA while you change keys here.</Note>
    </Section>
  );
}
