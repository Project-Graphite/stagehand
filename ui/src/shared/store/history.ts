import type { Settings } from '../bridge/bridge.ts';

export interface Change {
  label: string;
  before: Partial<Settings>;
  after: Partial<Settings>;
  at: number;
}

const transient: (keyof Settings)[] = ['WhitePreview'];

const same = (first: unknown, second: unknown) => JSON.stringify(first) === JSON.stringify(second);
const words = (key: string) => key.replace(/([a-z0-9])([A-Z])/g, '$1 $2').toLowerCase();

export const changedKeys = (current: Settings, next: Partial<Settings>) =>
  (Object.keys(next) as (keyof Settings)[]).filter((key) => !transient.includes(key) && !same(current[key], next[key]));

export const pick = (settings: Partial<Settings>, keys: (keyof Settings)[]) => Object.fromEntries(keys.map((key) => [key, settings[key]])) as Partial<Settings>;

export function describeChange(current: Settings, next: Partial<Settings>, keys: (keyof Settings)[]) {
  const from = current[keys[0]!] as unknown as Record<string, unknown>;
  const to = next[keys[0]!] as unknown as Record<string, unknown>;
  const fields = !Array.isArray(from) && from && to && typeof from === 'object' && typeof to === 'object' ? Object.keys(to).filter((field) => !same(from[field], to[field])) : [];
  const name = fields.length === 1 ? `${words(keys[0]!)} ${words(fields[0]!)}` : words(keys[0]!);
  return keys.length > 1 ? `${name} and ${keys.length - 1} more` : name;
}
