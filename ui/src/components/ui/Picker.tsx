import type { ReactNode } from 'react';
import { Dialog } from './Dialog.tsx';
import { Icon } from './Icon.tsx';

export function PickerDialog({ title, onClose, query, onQuery, filters, children, width = '56rem' }: { title: string; onClose: () => void; query: string; onQuery: (query: string) => void; filters?: ReactNode; children: ReactNode; width?: string }) {
  return (
    <Dialog onClose={onClose} title={title} width={width}>
      <div className="grid gap-4">
        <div className="flex flex-wrap items-center gap-3">
          <label className="relative min-w-56 flex-1">
            <Icon className="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-faint" name="search" size={15} />
            <input aria-label="Search" autoFocus className="field pl-9" onChange={(event) => onQuery(event.target.value)} placeholder="Search" value={query} />
          </label>
          {filters}
        </div>
        {children}
      </div>
    </Dialog>
  );
}
