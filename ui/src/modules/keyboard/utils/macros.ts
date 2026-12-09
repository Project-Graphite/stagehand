import { basicKeys, keyName } from './keycodes.ts';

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

export const keyOptions = basicKeys.filter(([key]) => key < 0xe0).map(([key, label]) => ({ value: String(key), label }));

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
