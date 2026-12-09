import { useEffect, useState, useSyncExternalStore } from 'react';
import { host, type UpdateInfo } from '../../../shared/bridge/bridge.ts';
import { Banner, Button, Row } from '../../../shared/components/ui/index.ts';

interface UpdateState {
  info: UpdateInfo | null;
  checking: boolean;
  failed: boolean;
}

const dismissedKey = 'stagehand.update.dismissed';
const listeners = new Set<() => void>();
let state: UpdateState = { info: null, checking: false, failed: false };

const publish = (next: UpdateState) => {
  state = next;
  listeners.forEach((listener) => listener());
};

function check(force: boolean) {
  if (state.checking) return;
  publish({ ...state, checking: true });
  void host.call('update.check', { force }).then(
    (info) => publish({ info, checking: false, failed: false }),
    () => publish({ ...state, checking: false, failed: true }),
  );
}

function useUpdate() {
  return useSyncExternalStore(
    (listener) => {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
    () => state,
  );
}

export function UpdateBanner() {
  const { info } = useUpdate();
  const [dismissed, setDismissed] = useState(() => localStorage.getItem(dismissedKey));

  useEffect(() => {
    check(false);
    const timer = setInterval(() => check(false), 6 * 3600 * 1000);
    return () => clearInterval(timer);
  }, []);

  if (!info?.available || dismissed === info.latest) return null;
  return (
    <div className="animate-pop mb-4">
      <Banner
        action={
          <div className="flex shrink-0 gap-1">
            {info.releaseUrl && (
              <Button icon="external" onClick={() => host.call('app.open', { url: info.releaseUrl! })} size="small" variant="text">
                Release notes
              </Button>
            )}
            {info.downloadUrl && (
              <Button icon="upload" onClick={() => host.call('app.open', { url: info.downloadUrl! })} size="small" variant="primary">
                Download
              </Button>
            )}
            <Button
              onClick={() => {
                localStorage.setItem(dismissedKey, info.latest ?? '');
                setDismissed(info.latest);
              }}
              size="small"
              variant="text"
            >
              Later
            </Button>
          </div>
        }
        title={`Stagehand ${info.latest} is available`}
      >
        You have {info.current}. Download the installer when you're ready; Stagehand never updates itself.
      </Banner>
    </div>
  );
}

export function UpdateRow() {
  const { info, checking, failed } = useUpdate();
  const offline = failed || info?.offline;
  const hint = checking
    ? 'Checking GitHub'
    : offline
      ? "Couldn't reach GitHub. Try again when you're online."
      : info?.available
        ? `Version ${info.latest} is available. You have ${info.current}.`
        : info?.checkedAt
          ? `You're up to date. Checked ${new Date(info.checkedAt).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' })}.`
          : 'Stagehand checks once a day.';

  return (
    <Row hint={hint} label="Updates">
      {info?.available && info.releaseUrl && (
        <Button icon="external" onClick={() => host.call('app.open', { url: info.releaseUrl! })} size="small" variant="text">
          Release notes
        </Button>
      )}
      {info?.available && info.downloadUrl && (
        <Button icon="upload" onClick={() => host.call('app.open', { url: info.downloadUrl! })} size="small" variant="primary">
          Download
        </Button>
      )}
      <Button disabled={checking} icon="repeat" onClick={() => check(true)} size="small">
        {checking ? 'Checking' : 'Check for updates'}
      </Button>
    </Row>
  );
}
