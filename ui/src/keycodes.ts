export const basicKeys: [number, string][] = [
  ...[...'ABCDEFGHIJKLMNOPQRSTUVWXYZ'].map((letter, index): [number, string] => [0x04 + index, letter]),
  ...[...'1234567890'].map((digit, index): [number, string] => [0x1e + index, digit]),
  [0x28, 'Enter'], [0x29, 'Esc'], [0x2a, 'Backspace'], [0x2b, 'Tab'], [0x2c, 'Space'], [0x2d, '-'], [0x2e, '='], [0x2f, '['], [0x30, ']'], [0x31, '\\'],
  [0x32, 'Non-US #'], [0x33, ';'], [0x34, "'"], [0x35, '`'], [0x36, ','], [0x37, '.'], [0x38, '/'], [0x39, 'Caps Lock'],
  ...Array.from({ length: 12 }, (_, index): [number, string] => [0x3a + index, `F${index + 1}`]),
  [0x46, 'Print Screen'], [0x47, 'Scroll Lock'], [0x48, 'Pause'], [0x49, 'Insert'], [0x4a, 'Home'], [0x4b, 'Page Up'], [0x4c, 'Delete'], [0x4d, 'End'], [0x4e, 'Page Down'],
  [0x4f, 'Right'], [0x50, 'Left'], [0x51, 'Down'], [0x52, 'Up'], [0x53, 'Num Lock'],
  [0x54, 'Num /'], [0x55, 'Num *'], [0x56, 'Num -'], [0x57, 'Num +'], [0x58, 'Num Enter'],
  ...Array.from({ length: 9 }, (_, index): [number, string] => [0x59 + index, `Num ${index + 1}`]),
  [0x62, 'Num 0'], [0x63, 'Num .'], [0x64, 'Non-US \\'], [0x65, 'Menu'], [0x66, 'Power (Mac)'], [0x67, 'Num ='],
  ...Array.from({ length: 12 }, (_, index): [number, string] => [0x68 + index, `F${index + 13}`]),
  [0x74, 'Execute'], [0x75, 'Help'], [0x76, 'Menu (old)'], [0x77, 'Select'], [0x78, 'Stop'], [0x79, 'Again'], [0x7a, 'Undo'], [0x7b, 'Cut'], [0x7c, 'Copy'], [0x7d, 'Paste'], [0x7e, 'Find'],
  [0x82, 'Locking Caps'], [0x83, 'Locking Num'], [0x84, 'Locking Scroll'], [0x85, 'Num ,'],
  [0x87, 'Ro'], [0x88, 'Kana'], [0x89, 'Yen'], [0x8a, 'Henkan'], [0x8b, 'Muhenkan'], [0x90, 'Han/Yeong'], [0x91, 'Hanja'], [0x99, 'Alt Erase'],
  [0xa5, 'System Power'], [0xa6, 'Sleep'], [0xa7, 'Wake'],
  [0xa8, 'Mute'], [0xa9, 'Volume Up'], [0xaa, 'Volume Down'], [0xab, 'Next Track'], [0xac, 'Previous Track'], [0xad, 'Stop'], [0xae, 'Play/Pause'],
  [0xaf, 'Media Select'], [0xb0, 'Eject'], [0xb1, 'Mail'], [0xb2, 'Calculator'], [0xb3, 'My Computer'],
  [0xb4, 'Browser Search'], [0xb5, 'Browser Home'], [0xb6, 'Browser Back'], [0xb7, 'Browser Forward'], [0xb8, 'Browser Stop'], [0xb9, 'Browser Refresh'], [0xba, 'Browser Favourites'],
  [0xbb, 'Fast Forward'], [0xbc, 'Rewind'], [0xbd, 'Screen Brighter'], [0xbe, 'Screen Dimmer'], [0xc1, 'Mission Control'], [0xc2, 'Launchpad'],
  [0xcd, 'Mouse Up'], [0xce, 'Mouse Down'], [0xcf, 'Mouse Left'], [0xd0, 'Mouse Right'],
  ...Array.from({ length: 8 }, (_, index): [number, string] => [0xd1 + index, `Mouse Button ${index + 1}`]),
  [0xd9, 'Wheel Up'], [0xda, 'Wheel Down'], [0xdb, 'Wheel Left'], [0xdc, 'Wheel Right'], [0xdd, 'Mouse Speed 0'], [0xde, 'Mouse Speed 1'], [0xdf, 'Mouse Speed 2'],
  [0xe0, 'Ctrl'], [0xe1, 'Shift'], [0xe2, 'Alt'], [0xe3, 'Win'], [0xe4, 'Right Ctrl'], [0xe5, 'Right Shift'], [0xe6, 'Right Alt'], [0xe7, 'Right Win'],
];

const lightingKeys: [number, string][] = [
  [0x7820, 'RGB On/Off'], [0x7821, 'Next Effect'], [0x7822, 'Previous Effect'], [0x7823, 'Hue +'], [0x7824, 'Hue -'], [0x7825, 'Saturation +'], [0x7826, 'Saturation -'],
  [0x7827, 'Brightness +'], [0x7828, 'Brightness -'], [0x7829, 'Speed +'], [0x782a, 'Speed -'],
  [0x782b, 'Solid Effect'], [0x782c, 'Breathing Effect'], [0x782d, 'Rainbow Effect'], [0x782e, 'Swirl Effect'], [0x782f, 'Snake Effect'], [0x7830, 'Knight Effect'], [0x7831, 'Christmas Effect'], [0x7832, 'Gradient Effect'],
];

const specialKeys: [number, string][] = [
  [0x7c16, 'Esc / `'], [0x7c1a, 'Shift / ('], [0x7c1b, 'Right Shift / )'], [0x7c18, 'Ctrl / ('], [0x7c19, 'Right Ctrl / )'], [0x7c1c, 'Alt / ('], [0x7c1d, 'Right Alt / )'], [0x7c1e, 'Shift / Enter'],
  [0x7013, 'Toggle NKRO'], [0x7c02, 'Debug'],
  [0x701b, 'Swap Ctrl/Win'], [0x701c, 'Unswap Ctrl/Win'], [0x701d, 'Toggle Ctrl/Win'], [0x7014, 'Swap Alt/Win'], [0x7015, 'Unswap Alt/Win'], [0x7016, 'Toggle Alt/Win'],
  [0x7009, 'Win Keys On'], [0x700a, 'Win Keys Off'], [0x700b, 'Toggle Win Keys'],
  [0x7c77, 'Fn1 (Fn3)'], [0x7c78, 'Fn2 (Fn3)'],
];

const names = new Map([...basicKeys, ...lightingKeys, ...specialKeys]);

const titles = new Map<number, string>([
  [0x0000, 'Does nothing'],
  [0x0001, 'Uses the key from the layer below'],
  [0x7c16, 'Esc, or ` with Shift or Win held'],
  [0x7c1a, 'Shift when held, ( when tapped'],
  [0x7c1b, 'Right Shift when held, ) when tapped'],
  [0x7c18, 'Ctrl when held, ( when tapped'],
  [0x7c19, 'Right Ctrl when held, ) when tapped'],
  [0x7c1c, 'Alt when held, ( when tapped'],
  [0x7c1d, 'Right Alt when held, ) when tapped'],
  [0x7c1e, 'Right Shift when held, Enter when tapped'],
  [0x7c77, 'Hold for layer 1, or layer 3 with Fn2 held'],
  [0x7c78, 'Hold for layer 2, or layer 3 with Fn1 held'],
]);

export const keyName = (key: number) => names.get(key) ?? `Key 0x${key.toString(16).padStart(2, '0')}`;

export const modifierBits = [
  { bit: 1, label: 'Ctrl' },
  { bit: 2, label: 'Shift' },
  { bit: 4, label: 'Alt' },
  { bit: 8, label: 'Win' },
] as const;

export const rightHand = 16;

export const modifierLabel = (mods: number) =>
  modifierBits
    .filter(({ bit }) => mods & bit)
    .map(({ label }) => (mods & rightHand ? `Right ${label}` : label))
    .join('+');

const layerKinds = [
  { base: 0x5220, short: 'MO', title: 'Layer {n} while held' },
  { base: 0x5260, short: 'TG', title: 'Turns layer {n} on or off' },
  { base: 0x52c0, short: 'TT', title: 'Layer {n} while held, or toggled by tapping a few times' },
  { base: 0x5280, short: 'OSL', title: 'Layer {n} for the next key press' },
  { base: 0x5200, short: 'TO', title: 'Switches to layer {n}' },
  { base: 0x5240, short: 'DF', title: 'Makes layer {n} the default' },
] as const;

export const customLabel = (index: number) => (index === 0 ? 'USB Mode' : `Custom ${index}`);

export function keycodeLabel(code: number): string {
  if (code === 0) return '';
  if (code === 1) return '▽';
  if (code <= 0xff) return keyName(code);
  if (code <= 0x1fff) return `${modifierLabel(code >> 8)}+${keyName(code & 0xff)}`;
  if (code <= 0x3fff) return `${modifierLabel((code >> 8) & 0x1f)} / ${keyName(code & 0xff)}`;
  if (code <= 0x4fff) return `L${(code >> 8) & 0xf} / ${keyName(code & 0xff)}`;
  if (code <= 0x51ff) return `L${(code >> 5) & 0xf}+${modifierLabel(code & 0x1f)}`;
  const layer = layerKinds.find(({ base }) => code >= base && code < base + 0x20);
  if (layer) return `${layer.short}(${code - layer.base})`;
  if (code >= 0x52a0 && code <= 0x52bf) return `One-shot ${modifierLabel(code & 0x1f)}`;
  if (code >= 0x7700 && code <= 0x777f) return `M${code - 0x7700}`;
  if (code >= 0x7e00 && code <= 0x7eff) return customLabel(code - 0x7e00);
  return names.get(code) ?? `0x${code.toString(16).padStart(4, '0')}`;
}

export function keycodeTitle(code: number): string {
  const title = titles.get(code);
  if (title) return title;
  if (code >= 0x2000 && code <= 0x3fff) return `${modifierLabel((code >> 8) & 0x1f)} when held, ${keyName(code & 0xff)} when tapped`;
  if (code >= 0x4000 && code <= 0x4fff) return `Layer ${(code >> 8) & 0xf} when held, ${keyName(code & 0xff)} when tapped`;
  if (code >= 0x5000 && code <= 0x51ff) return `Layer ${(code >> 5) & 0xf} with ${modifierLabel(code & 0x1f)} while held`;
  const layer = layerKinds.find(({ base }) => code >= base && code < base + 0x20);
  if (layer) return layer.title.replace('{n}', String(code - layer.base));
  if (code >= 0x52a0 && code <= 0x52bf) return `${modifierLabel(code & 0x1f)} for the next key press`;
  if (code >= 0x7700 && code <= 0x777f) return `Plays macro ${code - 0x7700}`;
  if (code >= 0x7e00 && code <= 0x7eff) return code === 0x7e00 ? "YUNZII's USB mode key" : `YUNZII's custom key ${code - 0x7e00}`;
  return keycodeLabel(code);
}

export interface KeycodeGroup {
  id: string;
  label: string;
  codes: number[];
}

const codesBetween = (from: number, to: number) => basicKeys.map(([code]) => code).filter((code) => code >= from && code <= to);
const shifted = [0x35, 0x1e, 0x1f, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x2d, 0x2e, 0x2f, 0x30, 0x31, 0x33, 0x34, 0x36, 0x37, 0x38].map((code) => 0x0200 | code);

export function keycodeGroups(layers: number, macros: number): KeycodeGroup[] {
  const layerNumbers = Array.from({ length: layers }, (_, layer) => layer);
  return [
    { id: 'basic', label: 'Basic', codes: [0x0000, 0x0001, ...codesBetween(0x04, 0x67), 0x85, ...codesBetween(0xe0, 0xe7)] },
    { id: 'media', label: 'Media and apps', codes: codesBetween(0xa5, 0xc2) },
    { id: 'lighting', label: 'Lighting', codes: lightingKeys.map(([code]) => code) },
    {
      id: 'layers',
      label: 'Layers',
      codes: [...layerKinds.flatMap(({ base }) => layerNumbers.map((layer) => base + layer)), 0x7c77, 0x7c78, ...layerNumbers.slice(1).map((layer) => 0x4000 | (layer << 8) | 0x2c)],
    },
    { id: 'macros', label: 'Macros', codes: Array.from({ length: macros }, (_, index) => 0x7700 + index) },
    { id: 'special', label: 'Special', codes: [...shifted, ...specialKeys.map(([code]) => code).filter((code) => code < 0x7c77), ...codesBetween(0x68, 0x84), ...codesBetween(0x87, 0x99), ...codesBetween(0xcd, 0xdf)] },
    { id: 'custom', label: 'YUNZII', codes: Array.from({ length: 32 }, (_, index) => 0x7e00 + index) },
  ];
}
