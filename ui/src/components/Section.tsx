import { SectionHeading } from '@project-graphite/ui';
import type { ReactNode } from 'react';

export function Section({ title, description, action, children }: { title: string; description?: ReactNode; action?: ReactNode; children: ReactNode }) {
  return (
    <section className="grid gap-3">
      <SectionHeading title={title} description={description} action={action} />
      <div className="panel-rows bg-surface/60">{children}</div>
    </section>
  );
}

export function Row({ label, hint, children }: { label: ReactNode; hint?: ReactNode; children: ReactNode }) {
  return (
    <div className="panel-row flex flex-wrap items-center justify-between gap-x-6 gap-y-3">
      <div className="min-w-0">
        <p className="text-body text-ink">{label}</p>
        {hint && <p className="text-small text-muted">{hint}</p>}
      </div>
      <div className="flex shrink-0 items-center gap-2">{children}</div>
    </div>
  );
}

export function Note({ children }: { children: ReactNode }) {
  return <p className="panel-row text-small text-muted">{children}</p>;
}
