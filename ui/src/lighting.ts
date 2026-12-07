import type { DeviceLighting, EffectInfo, EffectSetting, LightingLibrary, LightingProfile } from './bridge.ts';

export const colourless = (info: EffectInfo | undefined) => !info || info.Colors.length === 0;

export const hasGains = (device: Pick<DeviceLighting, 'Red' | 'Green' | 'Blue'>) => device.Red !== 100 || device.Green !== 100 || device.Blue !== 100;

export const channels = (hex: string) => [1, 3, 5].map((start) => parseInt(hex.slice(start, start + 2), 16));

export const toHex = (values: number[]) => `#${values.map((value) => Math.max(0, Math.min(255, Math.round(value))).toString(16).padStart(2, '0')).join('')}`.toUpperCase();

export function adjustColour(hex: string, device: Pick<DeviceLighting, 'Red' | 'Green' | 'Blue'>) {
  const [red, green, blue] = channels(hex) as [number, number, number];
  return toHex([(red * device.Red) / 100, (green * device.Green) / 100, (blue * device.Blue) / 100]);
}

export function warmColour(hex: string, warmth: number) {
  const values = channels(hex);
  if (warmth === 0 || values.every((value) => value === 0)) return hex;
  const strength = Math.abs(warmth) / 100;
  const offset = 0.1 * strength * Math.min(1, Math.max(...values) / 32);
  const scales = warmth < 0 ? [1 - 0.8 * strength, 1 - 0.2 * strength, 1 + 0.9 * strength] : [1 + 0.9 * strength, 1 + 0.15 * strength, 1 - 0.8 * strength];
  return toHex(values.map((value, index) => Math.max(0, Math.min(1, (offset + value / 255) * scales[index]!)) * 255));
}

export const lighten = (hex: string, amount: number) => toHex(channels(hex).map((value) => value + (255 - value) * amount));

export const followsLighting = 'Lighting';

export function primaryColour(profile: LightingProfile | undefined) {
  const device = profile?.Devices.find((candidate) => candidate.Included);
  return profile && device ? (deviceEffect(profile, device).Colors.find((colour) => Math.max(...channels(colour)) >= 48) ?? null) : null;
}

export function activeLighting(lighting: LightingLibrary | null, lightsOff: boolean) {
  const profile = lighting?.profiles.find((candidate) => candidate.Id === lighting.activeProfile && candidate.Devices.length > 0);
  const colour = lightsOff ? null : primaryColour(profile);
  return { colour, name: profile?.Name ?? '', problem: lightsOff ? 'Lights off' : !profile ? 'No active profile' : !colour ? 'No colour in the profile' : '' };
}

export const correctedColour =(hex: string, device: DeviceLighting) => warmColour(adjustColour(hex, device), device.Warmth);

export const deviceEffect = (profile: LightingProfile, device: DeviceLighting): EffectSetting => (profile.Together ? profile.All : device.Effect);

export type PreviewKind = 'rainbow' | 'morph' | 'solid' | 'pulse' | 'flow' | 'meteor' | 'sparkle' | 'ripple' | 'glitch';

const kinds: Record<number, PreviewKind> = {
  1: 'rainbow',
  2: 'morph',
  3: 'solid',
  4: 'pulse',
  5: 'flow',
  6: 'meteor',
  8: 'sparkle',
  9: 'flow',
  10: 'flow',
  11: 'flow',
  12: 'meteor',
  16: 'sparkle',
  21: 'pulse',
  22: 'pulse',
  26: 'ripple',
  27: 'pulse',
  29: 'flow',
  30: 'ripple',
  1000: 'glitch',
};

export const previewKind = (effect: number): PreviewKind => kinds[effect] ?? 'solid';

export const rainbowStops = ['#FF3B30', '#FF9F0A', '#FFD60A', '#30D158', '#0A84FF', '#BF5AF2', '#FF3B30'];

export function stripColours(effect: EffectSetting, device?: DeviceLighting) {
  const colours = effect.Colors.length > 0 ? effect.Colors : rainbowStops.slice(0, 4);
  return device ? colours.map((colour) => correctedColour(colour, device)) : colours;
}

export function profileColours(profile: LightingProfile, effects: EffectInfo[]) {
  const settings = profile.Together ? [profile.All] : profile.Devices.filter((device) => device.Included).map((device) => device.Effect);
  const colours = settings.flatMap((setting) => (colourless(effects.find((info) => info.Id === setting.Effect)) ? rainbowStops.slice(0, 6) : setting.Colors));
  return colours.length > 0 ? colours : rainbowStops;
}
