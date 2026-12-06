export type MacroStep =
  | { kind: 'text'; text: string }
  | { kind: 'tap' | 'down' | 'up'; key: number }
  | { kind: 'delay'; ms: number }
  | { kind: 'raw'; bytes: number[] };

export type Macro = MacroStep[];

const prefix = 1;
const keyKinds = ['tap', 'down', 'up'] as const;
const delayCode = 4;
const delayEnd = 124;
const isText = (byte: number) => byte === 9 || byte === 10 || (byte >= 32 && byte <= 126);

export function parseMacros(bytes: number[], count: number): Macro[] {
  const macros: Macro[] = [];
  let steps: Macro = [];
  const push = (step: MacroStep) => {
    const last = steps[steps.length - 1];
    if (step.kind === 'text' && last?.kind === 'text') last.text += step.text;
    else steps.push(step);
  };
  const byteAt = (index: number) => bytes[index] ?? 0;
  for (let at = 0; at < bytes.length && macros.length < count; ) {
    const byte = byteAt(at);
    const code = byteAt(at + 1);
    const kind = keyKinds[code - 1];
    const end = byte === prefix && code === delayCode ? bytes.indexOf(delayEnd, at + 2) : -1;
    if (byte === 0) {
      macros.push(steps);
      steps = [];
      at += 1;
    } else if (byte === prefix && kind) {
      push({ kind, key: byteAt(at + 2) });
      at += 3;
    } else if (end > 0) {
      push({ kind: 'delay', ms: Number(String.fromCharCode(...bytes.slice(at + 2, end))) });
      at = end + 1;
    } else if (byte === prefix && code >= 5 && code <= 7) {
      push({ kind: 'raw', bytes: bytes.slice(at, at + 4) });
      at += 4;
    } else if (isText(byte)) {
      push({ kind: 'text', text: String.fromCharCode(byte) });
      at += 1;
    } else {
      push({ kind: 'raw', bytes: [byte] });
      at += 1;
    }
  }
  return Array.from({ length: count }, (_, index) => macros[index] ?? []);
}

export function serializeMacros(macros: Macro[]): number[] {
  return macros.flatMap((steps) => [
    ...steps.flatMap((step) => {
      switch (step.kind) {
        case 'text':
          return [...step.text].map((character) => character.charCodeAt(0));
        case 'delay':
          return [prefix, delayCode, ...[...String(step.ms)].map((digit) => digit.charCodeAt(0)), delayEnd];
        case 'raw':
          return step.bytes;
        default:
          return [prefix, keyKinds.indexOf(step.kind) + 1, step.key];
      }
    }),
    0,
  ]);
}

export const typeable = (text: string) => [...text].every((character) => isText(character.charCodeAt(0)));

export const modifiers = [
  { key: 0xe0, label: 'Ctrl' },
  { key: 0xe1, label: 'Shift' },
  { key: 0xe2, label: 'Alt' },
  { key: 0xe3, label: 'Win' },
] as const;

const named: [number, string][] = [
  ...[...'ABCDEFGHIJKLMNOPQRSTUVWXYZ'].map((letter, index): [number, string] => [0x04 + index, letter]),
  ...[...'1234567890'].map((digit, index): [number, string] => [0x1e + index, digit]),
  [0x28, 'Enter'], [0x29, 'Esc'], [0x2a, 'Backspace'], [0x2b, 'Tab'], [0x2c, 'Space'], [0x2d, '-'], [0x2e, '='], [0x2f, '['], [0x30, ']'], [0x31, '\\'],
  [0x33, ';'], [0x34, "'"], [0x35, '`'], [0x36, ','], [0x37, '.'], [0x38, '/'], [0x39, 'Caps Lock'],
  ...Array.from({ length: 12 }, (_, index): [number, string] => [0x3a + index, `F${index + 1}`]),
  [0x46, 'Print Screen'], [0x47, 'Scroll Lock'], [0x48, 'Pause'], [0x49, 'Insert'], [0x4a, 'Home'], [0x4b, 'Page Up'], [0x4c, 'Delete'], [0x4d, 'End'], [0x4e, 'Page Down'],
  [0x4f, 'Right'], [0x50, 'Left'], [0x51, 'Down'], [0x52, 'Up'], [0x53, 'Num Lock'],
  [0x54, 'Num /'], [0x55, 'Num *'], [0x56, 'Num -'], [0x57, 'Num +'], [0x58, 'Num Enter'],
  ...Array.from({ length: 9 }, (_, index): [number, string] => [0x59 + index, `Num ${index + 1}`]),
  [0x62, 'Num 0'], [0x63, 'Num .'], [0x65, 'Menu'],
  ...Array.from({ length: 12 }, (_, index): [number, string] => [0x68 + index, `F${index + 13}`]),
  [0xa8, 'Mute'], [0xa9, 'Volume Up'], [0xaa, 'Volume Down'], [0xab, 'Next Track'], [0xac, 'Previous Track'], [0xad, 'Stop'], [0xae, 'Play/Pause'],
  [0xe0, 'Ctrl'], [0xe1, 'Shift'], [0xe2, 'Alt'], [0xe3, 'Win'], [0xe4, 'Right Ctrl'], [0xe5, 'Right Shift'], [0xe6, 'Right Alt'], [0xe7, 'Right Win'],
];

const names = new Map(named);

export const keyOptions = named.filter(([key]) => key < 0xe0).map(([key, label]) => ({ value: String(key), label }));

export const keyName = (key: number) => names.get(key) ?? `Key 0x${key.toString(16).padStart(2, '0')}`;

export function pressSteps(key: number, held: number[]): MacroStep[] {
  return [...held.map((mod): MacroStep => ({ kind: 'down', key: mod })), { kind: 'tap', key }, ...[...held].reverse().map((mod): MacroStep => ({ kind: 'up', key: mod }))];
}

export interface MacroChunk {
  start: number;
  end: number;
  label: string;
  kind: 'keys' | 'text' | 'delay' | 'other';
}

export function chunkMacro(steps: Macro): MacroChunk[] {
  const chunks: MacroChunk[] = [];
  let at = 0;
  for (let step = steps[0]; step; step = steps[at]) {
    let next = at;
    const held: number[] = [];
    while (steps[next]?.kind === 'down') held.push((steps[next++] as { key: number }).key);
    const tapped = steps[next]?.kind === 'tap' ? (steps[next++] as { key: number }).key : null;
    const released: number[] = [];
    while (steps[next]?.kind === 'up' && released.length < held.length) released.push((steps[next++] as { key: number }).key);
    const combo = held.length > 0 && released.length === held.length && held.every((key) => released.includes(key));
    if (combo || (held.length === 0 && tapped !== null)) {
      chunks.push({ start: at, end: next, kind: 'keys', label: [...held, ...(tapped === null ? [] : [tapped])].map(keyName).join(' + ') });
      at = next;
      continue;
    }
    const label =
      step.kind === 'text' ? step.text
      : step.kind === 'delay' ? `wait ${step.ms} ms`
      : step.kind === 'down' ? `hold ${keyName(step.key)}`
      : step.kind === 'up' ? `release ${keyName(step.key)}`
      : step.kind === 'raw' ? `code ${step.bytes.map((byte) => byte.toString(16).padStart(2, '0')).join(' ')}`
      : keyName(step.key);
    chunks.push({ start: at, end: at + 1, kind: step.kind === 'text' ? 'text' : step.kind === 'delay' ? 'delay' : step.kind === 'raw' ? 'other' : 'keys', label });
    at += 1;
  }
  return chunks;
}
