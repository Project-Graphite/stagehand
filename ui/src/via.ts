import { basicKeys } from './keycodes.ts';

export const keysPerLayer = 90;
const vendorProductId = 0x28e930af;

const qmkNames: Record<number, string> = {
  0: 'KC_NO',
  1: 'KC_TRNS',
  0x28: 'KC_ENT', 0x29: 'KC_ESC', 0x2a: 'KC_BSPC', 0x2b: 'KC_TAB', 0x2c: 'KC_SPC', 0x2d: 'KC_MINS', 0x2e: 'KC_EQL', 0x2f: 'KC_LBRC', 0x30: 'KC_RBRC', 0x31: 'KC_BSLS',
  0x32: 'KC_NUHS', 0x33: 'KC_SCLN', 0x34: 'KC_QUOT', 0x35: 'KC_GRV', 0x36: 'KC_COMM', 0x37: 'KC_DOT', 0x38: 'KC_SLSH', 0x39: 'KC_CAPS',
  0x46: 'KC_PSCR', 0x47: 'KC_SCRL', 0x48: 'KC_PAUS', 0x49: 'KC_INS', 0x4a: 'KC_HOME', 0x4b: 'KC_PGUP', 0x4c: 'KC_DEL', 0x4d: 'KC_END', 0x4e: 'KC_PGDN',
  0x4f: 'KC_RGHT', 0x50: 'KC_LEFT', 0x51: 'KC_DOWN', 0x52: 'KC_UP', 0x53: 'KC_NUM', 0x54: 'KC_PSLS', 0x55: 'KC_PAST', 0x56: 'KC_PMNS', 0x57: 'KC_PPLS', 0x58: 'KC_PENT',
  0x62: 'KC_P0', 0x63: 'KC_PDOT', 0x64: 'KC_NUBS', 0x65: 'KC_APP', 0x66: 'KC_KB_POWER', 0x67: 'KC_PEQL',
  0xa5: 'KC_PWR', 0xa6: 'KC_SLEP', 0xa7: 'KC_WAKE', 0xa8: 'KC_MUTE', 0xa9: 'KC_VOLU', 0xaa: 'KC_VOLD', 0xab: 'KC_MNXT', 0xac: 'KC_MPRV', 0xad: 'KC_MSTP', 0xae: 'KC_MPLY',
  0xaf: 'KC_MSEL', 0xb0: 'KC_EJCT', 0xb1: 'KC_MAIL', 0xb2: 'KC_CALC', 0xb3: 'KC_MYCM', 0xb4: 'KC_WSCH', 0xb5: 'KC_WHOM', 0xb6: 'KC_WBAK', 0xb7: 'KC_WFWD', 0xb8: 'KC_WSTP',
  0xb9: 'KC_WREF', 0xba: 'KC_WFAV', 0xbb: 'KC_MFFD', 0xbc: 'KC_MRWD', 0xbd: 'KC_BRIU', 0xbe: 'KC_BRID', 0xc1: 'KC_MCTL', 0xc2: 'KC_LPAD',
  0xe0: 'KC_LCTL', 0xe1: 'KC_LSFT', 0xe2: 'KC_LALT', 0xe3: 'KC_LGUI', 0xe4: 'KC_RCTL', 0xe5: 'KC_RSFT', 0xe6: 'KC_RALT', 0xe7: 'KC_RGUI',
  0x7820: 'RGB_TOG', 0x7821: 'RGB_MOD', 0x7822: 'RGB_RMOD', 0x7823: 'RGB_HUI', 0x7824: 'RGB_HUD', 0x7825: 'RGB_SAI', 0x7826: 'RGB_SAD', 0x7827: 'RGB_VAI', 0x7828: 'RGB_VAD',
  0x7829: 'RGB_SPI', 0x782a: 'RGB_SPD', 0x782b: 'RGB_MODE_PLAIN', 0x782c: 'RGB_MODE_BREATHE', 0x782d: 'RGB_MODE_RAINBOW', 0x782e: 'RGB_MODE_SWIRL', 0x782f: 'RGB_MODE_SNAKE',
  0x7830: 'RGB_MODE_KNIGHT', 0x7831: 'RGB_MODE_XMAS', 0x7832: 'RGB_MODE_GRADIENT',
};

for (const [code] of basicKeys) {
  if (qmkNames[code]) continue;
  if (code >= 0x04 && code <= 0x1d) qmkNames[code] = `KC_${String.fromCharCode(65 + code - 0x04)}`;
  else if (code >= 0x1e && code <= 0x26) qmkNames[code] = `KC_${code - 0x1d}`;
  else if (code === 0x27) qmkNames[code] = 'KC_0';
  else if (code >= 0x3a && code <= 0x45) qmkNames[code] = `KC_F${code - 0x39}`;
  else if (code >= 0x59 && code <= 0x61) qmkNames[code] = `KC_P${code - 0x58}`;
  else if (code >= 0x68 && code <= 0x73) qmkNames[code] = `KC_F${code - 0x5b}`;
}

const codesByName = new Map(Object.entries(qmkNames).map(([code, name]) => [name, Number(code)]));
const layerKinds = { MO: 0x5220, TG: 0x5260, TO: 0x5200, TT: 0x52c0, DF: 0x5240, OSL: 0x5280 } as const;
const modifiers = [
  { name: 'CTL', bit: 0x01 },
  { name: 'SFT', bit: 0x02 },
  { name: 'ALT', bit: 0x04 },
  { name: 'GUI', bit: 0x08 },
] as const;
const rightHand = 0x10;

const hex = (code: number) => `0x${code.toString(16).padStart(4, '0')}`;

export function viaName(code: number): string {
  const known = qmkNames[code];
  if (known) return known;
  if (code >= 0x100 && code <= 0x1fff) {
    const key = qmkNames[code & 0xff];
    const mods = (code >> 8) & 0x1f;
    const side = mods & rightHand ? 'R' : 'L';
    const present = modifiers.filter(({ bit }) => mods & bit);
    if (key && present.length > 0) return present.reduceRight((inner, { name }) => `${side}${name}(${inner})`, key);
  }
  if (code >= 0x2000 && code <= 0x3fff) {
    const key = qmkNames[code & 0xff];
    const mods = (code >> 8) & 0x1f;
    const only = modifiers.filter(({ bit }) => mods & bit);
    if (key && only.length === 1) return `${mods & rightHand ? 'R' : 'L'}${only[0]!.name}_T(${key})`;
  }
  if (code >= 0x4000 && code <= 0x4fff && qmkNames[code & 0xff]) return `LT(${(code >> 8) & 0xf}, ${qmkNames[code & 0xff]})`;
  for (const [kind, base] of Object.entries(layerKinds)) if (code >= base && code < base + 0x20) return `${kind}(${code - base})`;
  if (code >= 0x7700 && code <= 0x777f) return `MACRO${code - 0x7700}`;
  return hex(code);
}

function codeOf(token: string | number): number | null {
  if (typeof token === 'number') return Number.isInteger(token) && token >= 0 && token <= 0xffff ? token : null;
  const text = token.trim();
  if (/^0x[0-9a-f]{1,4}$/i.test(text)) return parseInt(text.slice(2), 16);
  const known = codesByName.get(text);
  if (known !== undefined) return known;
  const layer = /^(MO|TG|TO|TT|DF|OSL)\((\d+)\)$/.exec(text);
  if (layer && Number(layer[2]) < 0x20) return layerKinds[layer[1] as keyof typeof layerKinds] + Number(layer[2]);
  const macro = /^MACRO(\d+)$/.exec(text);
  if (macro && Number(macro[1]) < 0x80) return 0x7700 + Number(macro[1]);
  const layerTap = /^LT\((\d+),\s*(.+)\)$/.exec(text);
  if (layerTap && Number(layerTap[1]) < 0x10) {
    const key = codeOf(layerTap[2]!);
    return key !== null && key <= 0xff ? 0x4000 | (Number(layerTap[1]) << 8) | key : null;
  }
  const tap = /^([LR])(CTL|SFT|ALT|GUI)_T\((.+)\)$/.exec(text);
  if (tap) {
    const key = codeOf(tap[3]!);
    return key !== null && key <= 0xff ? 0x2000 | ((modifiers.find(({ name }) => name === tap[2])!.bit | (tap[1] === 'R' ? rightHand : 0)) << 8) | key : null;
  }
  const modded = /^([LR])(CTL|SFT|ALT|GUI)\((.+)\)$/.exec(text);
  if (modded) {
    const inner = codeOf(modded[3]!);
    const bits = (modifiers.find(({ name }) => name === modded[2])!.bit | (modded[1] === 'R' ? rightHand : 0)) << 8;
    if (inner === null || inner > 0x1fff || (inner & 0xff00 && ((inner & 0x1000) !== 0) !== (modded[1] === 'R'))) return null;
    return inner | bits;
  }
  return null;
}

export function exportVia(name: string, keymap: number[], encoders: number[] | null) {
  const layers = keymap.length / keysPerLayer;
  return JSON.stringify(
    {
      name,
      vendorProductId,
      layers: Array.from({ length: layers }, (_, layer) => keymap.slice(layer * keysPerLayer, (layer + 1) * keysPerLayer).map(viaName)),
      ...(encoders && { encoders: Array.from({ length: layers }, (_, layer) => [[viaName(encoders[layer * 2] ?? 0), viaName(encoders[layer * 2 + 1] ?? 0)]]) }),
    },
    null,
    2,
  );
}

export function parseVia(text: string, layerCount: number, fallbackName: string): { name: string; keymap: number[]; encoders: number[] | null } {
  let layout: { name?: unknown; vendorProductId?: unknown; layers?: unknown; encoders?: unknown };
  try {
    layout = JSON.parse(text);
  } catch {
    throw new Error("That file isn't valid JSON.");
  }
  if (!layout || !Array.isArray(layout.layers) || layout.layers.length === 0) throw new Error("That file isn't a VIA keymap: it has no layers.");
  if (layout.vendorProductId !== undefined && layout.vendorProductId !== vendorProductId) throw new Error('That VIA keymap is for a different keyboard.');
  if (layout.layers.length > layerCount) throw new Error(`That keymap has ${layout.layers.length} layers and the keyboard has ${layerCount}.`);
  const unknown: string[] = [];
  const keymap: number[] = [];
  layout.layers.forEach((layer: unknown, index) => {
    if (!Array.isArray(layer) || layer.length !== keysPerLayer) throw new Error(`Layer ${index} has ${Array.isArray(layer) ? layer.length : 0} keys and the keyboard has ${keysPerLayer} per layer.`);
    for (const token of layer) {
      const code = typeof token === 'string' || typeof token === 'number' ? codeOf(token) : null;
      if (code === null) unknown.push(String(token));
      else keymap.push(code);
    }
  });
  if (unknown.length > 0) throw new Error(`Stagehand doesn't know the keycode ${unknown.slice(0, 3).join(', ')}${unknown.length > 3 ? ` and ${unknown.length - 3} more` : ''}.`);
  let encoders: number[] | null = null;
  if (Array.isArray(layout.encoders) && layout.encoders.length === layout.layers.length) {
    encoders = layout.encoders.flatMap((layer: unknown) => {
      const pair = Array.isArray(layer) && Array.isArray(layer[0]) ? layer[0] : [];
      return [0, 1].map((side) => codeOf(pair[side] as string | number) ?? 1);
    });
  }
  const blank = (layerCount - layout.layers.length) * keysPerLayer;
  return {
    name: typeof layout.name === 'string' && layout.name.trim() ? layout.name.trim() : fallbackName,
    keymap: [...keymap, ...Array<number>(blank).fill(1)],
    encoders: encoders && [...encoders, ...Array<number>((layerCount - layout.layers.length) * 2).fill(1)],
  };
}
