export function clock(seconds: number) {
  const whole = Math.max(0, Math.floor(seconds));
  const minutes = Math.floor(whole / 60);
  return `${minutes}:${String(whole % 60).padStart(2, '0')}`;
}

export function signed(value: number, digits: number, unit: string) {
  return `${value > 0 ? '+' : ''}${value.toFixed(digits)} ${unit}`;
}

export function time(iso: string) {
  return new Date(iso).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
}

export function ids(list: string) {
  return new Set(list.split(',').filter(Boolean));
}

const keyNames: Record<string, string> = {
  Oem1: ';', OemSemicolon: ';', OemPlus: '=', OemComma: ',', OemMinus: '-', OemPeriod: '.', Oem2: '/', OemQuestion: '/', Oem3: '`', OemTilde: '`',
  Oem4: '[', OemOpenBrackets: '[', Oem5: '\\', OemPipe: '\\', Oem6: ']', OemCloseBrackets: ']', Oem7: "'", OemQuotes: "'", Oem102: '\\', OemBackslash: '\\',
};

export function hotkeyLabel(hotkey: string) {
  return hotkey ? hotkey.split('+').map((part) => keyNames[part] ?? (/^D\d$/.test(part) ? part.slice(1) : part)) : [];
}

const capitalised = (text: string) => text.charAt(0).toUpperCase() + text.slice(1);

const spaced = (id: string) => id.replace(/[-_]+/g, ' ').replace(/([a-z])(?=[A-Z0-9])/g, '$1 ').replace(/([0-9])(?=[A-Za-z])/g, '$1 ');

export function templateLabel(id: string) {
  const saved = /^(\d{4})(\d{2})(\d{2})-/.exec(id);
  if (saved) return `Saved ${new Date(Number(saved[1]), Number(saved[2]) - 1, Number(saved[3])).toLocaleDateString([], { day: 'numeric', month: 'short', year: 'numeric' })}`;
  const scene = /^3D(\d*)(.*)$/.exec(id);
  if (scene) return scene[2] ? capitalised(spaced(scene[2])) : `Scene ${scene[1]}`;
  return capitalised(spaced(id));
}
