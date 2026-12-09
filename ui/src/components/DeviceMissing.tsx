import { useState, type ReactNode } from 'react';
import { Button, Icon, type IconName } from './ui/index.ts';

export function DeviceMissing({ icon, title, children, onRetry }: { icon: IconName; title: string; children?: ReactNode; onRetry: () => Promise<unknown> | void }) {
  const [state, setState] = useState<'idle' | 'checking' | 'missing'>('idle');

  const retry = async () => {
    setState('checking');
    await Promise.all([Promise.resolve(onRetry()).catch(() => undefined), new Promise((done) => setTimeout(done, 450))]);
    setState('missing');
  };

  return (
    <div className="panel animate-pop flex flex-wrap items-center gap-4 p-4" role="status">
      <span className="relative grid size-10 shrink-0 place-items-center rounded-full bg-raised text-muted">
        <Icon name={icon} size={18} />
        {state === 'checking' && <span className="absolute inset-0 animate-ping rounded-full border border-accent/60" />}
      </span>
      <div className="min-w-0 flex-1 basis-56">
        <p className="text-body">{title}</p>
        <p className="text-small text-muted">
          {state === 'missing' && 'Still not found. '}
          {children}
        </p>
      </div>
      <Button disabled={state === 'checking'} icon="repeat" onClick={retry} size="small">
        {state === 'checking' ? 'Checking' : 'Try again'}
      </Button>
    </div>
  );
}
