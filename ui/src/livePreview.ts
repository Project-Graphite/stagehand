import { host, type Settings } from './bridge.ts';

type Preview = Partial<Pick<Settings, 'KeyboardLight' | 'MicLight' | 'MusicSyncBrightness'>>;

const interval = 80;
const heartbeat = 1000;

let latest: Preview | null = null;
let sentAt = 0;
let trailing = 0;
let beat = 0;

function send() {
  trailing = 0;
  sentAt = performance.now();
  void host.call('lighting.preview', latest!);
}

export function preview(patch: Preview) {
  latest = patch;
  beat ||= window.setInterval(send, heartbeat);
  const wait = interval - (performance.now() - sentAt);
  if (wait <= 0) {
    clearTimeout(trailing);
    send();
  } else trailing ||= window.setTimeout(send, wait);
}

export const previewColour = (build: (colour: string) => Preview) => (colour: string | null) => (colour ? preview(build(colour)) : endPreview(true));

export function endPreview(revert: boolean) {
  clearTimeout(trailing);
  clearInterval(beat);
  trailing = 0;
  beat = 0;
  const active = latest !== null;
  latest = null;
  if (revert && active) void host.call('lighting.preview', {});
}
