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
