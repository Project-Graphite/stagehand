import { useEffect, useId, useRef, useState, type DragEvent, type KeyboardEvent, type ReactNode } from 'react';
import { Icon, type IconName } from './Icon.tsx';

export function PageHeader({ title, actions, children }: { title: ReactNode; actions?: ReactNode; children?: ReactNode }) {
  return (
    <header className="flex flex-wrap items-end justify-between gap-x-6 gap-y-3">
      <div className="min-w-0">
        <h1 className="text-title">{title}</h1>
        {children && <p className="mt-1 max-w-2xl text-small text-muted">{children}</p>}
      </div>
      {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
    </header>
  );
}

export function SectionHeading({ title, description, action }: { title: ReactNode; description?: ReactNode; action?: ReactNode }) {
  return (
    <div className="flex flex-wrap items-end justify-between gap-x-4 gap-y-2">
      <div className="min-w-0">
        <h2 className="text-h3">{title}</h2>
        {description && <p className="mt-0.5 max-w-2xl text-small text-muted">{description}</p>}
      </div>
      {action}
    </div>
  );
}

export function Section({ title, description, action, children }: { title?: string; description?: ReactNode; action?: ReactNode; children: ReactNode }) {
  return (
    <section className="grid gap-2.5">
      {title && <SectionHeading action={action} description={description} title={title} />}
      <div className="panel-rows">{children}</div>
    </section>
  );
}

export function Row({ label, hint, favourite, children }: { label: ReactNode; hint?: ReactNode; favourite?: string; children?: ReactNode }) {
  return (
    <div data-fav={favourite} className="panel-row flex flex-wrap items-center justify-between gap-x-6 gap-y-2">
      <div className="min-w-0 flex-1 basis-48">
        <div className="text-body">{label}</div>
        {hint && <div className="text-small text-muted">{hint}</div>}
      </div>
      {children != null && <div className="flex max-w-full shrink-0 items-center gap-2">{children}</div>}
    </div>
  );
}

export function Note({ children }: { children: ReactNode }) {
  return <p className="panel-row text-small text-muted">{children}</p>;
}

export function Tabs<T extends string>({ id, label, tabs, value, onChange }: { id: string; label: string; tabs: { value: T; label: string; icon?: IconName }[]; value: T; onChange: (value: T) => void }) {
  const move = (event: KeyboardEvent<HTMLDivElement>) => {
    const index = tabs.findIndex((tab) => tab.value === value);
    const next =
      event.key === 'ArrowRight' ? (index + 1) % tabs.length
      : event.key === 'ArrowLeft' ? (index - 1 + tabs.length) % tabs.length
      : event.key === 'Home' ? 0
      : event.key === 'End' ? tabs.length - 1
      : -1;
    if (next < 0) return;
    event.preventDefault();
    onChange(tabs[next]!.value);
    (event.currentTarget.children[next] as HTMLElement).focus();
  };
  return (
    <div aria-label={label} className="tabs" onKeyDown={move} role="tablist">
      {tabs.map((tab) => (
        <button aria-controls={`${id}-panel`} aria-selected={tab.value === value} id={`${id}-tab-${tab.value}`} key={tab.value} onClick={() => onChange(tab.value)} role="tab" tabIndex={tab.value === value ? 0 : -1} type="button">
          {tab.label}
        </button>
      ))}
    </div>
  );
}

export function TabPanel({ id, value, children }: { id: string; value: string; children: ReactNode }) {
  return (
    <div aria-labelledby={`${id}-tab-${value}`} className="contents" id={`${id}-panel`} role="tabpanel">
      {children}
    </div>
  );
}

export function EmptyState({ icon, title, children, action }: { icon?: IconName; title: string; children?: ReactNode; action?: ReactNode }) {
  return (
    <div className="grid justify-items-center gap-3 rounded-(--radius-card) border border-dashed border-line px-6 py-12 text-center">
      {icon && (
        <span className="grid size-11 place-items-center rounded-full bg-raised text-muted">
          <Icon name={icon} size={20} />
        </span>
      )}
      <div className="grid gap-1">
        <p className="text-h3">{title}</p>
        {children && <p className="mx-auto max-w-md text-small text-muted">{children}</p>}
      </div>
      {action}
    </div>
  );
}

export function Disclosure({ title, description, children, open: initial = false }: { title: ReactNode; description?: ReactNode; children: ReactNode; open?: boolean }) {
  const [open, setOpen] = useState(initial);
  const id = useId();
  return (
    <div className="panel overflow-hidden">
      <button aria-controls={id} aria-expanded={open} className="flex w-full items-center justify-between gap-3 bg-transparent px-4 py-3 text-left" onClick={() => setOpen(!open)} type="button">
        <span className="min-w-0">
          <span className="block text-body">{title}</span>
          {description && <span className="block text-small text-muted">{description}</span>}
        </span>
        <Icon className={`shrink-0 text-muted transition-transform ${open ? 'rotate-180' : ''}`} name="chevron-down" size={16} />
      </button>
      {open && (
        <div className="border-t border-line-soft" id={id}>
          {children}
        </div>
      )}
    </div>
  );
}

export function OptionTile({ selected, onSelect, children, label, favourite, className = '' }: { selected: boolean; onSelect: () => void; children?: ReactNode; label: ReactNode; favourite?: string; className?: string }) {
  return (
    <button aria-pressed={selected} className={`tile ${className}`} data-fav={favourite} onClick={onSelect} type="button">
      {children}
      <span className="text-small">{label}</span>
    </button>
  );
}

export function OptionGrid({ children, min = '9rem' }: { children: ReactNode; min?: string }) {
  return (
    <div className="grid gap-2.5" style={{ gridTemplateColumns: `repeat(auto-fill, minmax(${min}, 1fr))` }}>
      {children}
    </div>
  );
}

export function SortableList<T>({ items, getKey, onReorder, renderItem, label, className = 'grid gap-2' }: {
  items: T[];
  getKey: (item: T) => string;
  onReorder: (items: T[]) => void;
  renderItem: (item: T, state: { index: number; grip: ReactNode; first: boolean; last: boolean; move: (by: -1 | 1) => void }) => ReactNode;
  label: string;
  className?: string;
}) {
  const [armed, setArmed] = useState<number | null>(null);
  const [dragging, setDragging] = useState<number | null>(null);
  const [over, setOver] = useState<number | null>(null);

  const reorder = (from: number, to: number) => {
    if (from === to || to < 0 || to >= items.length) return;
    const next = [...items];
    next.splice(to, 0, ...next.splice(from, 1));
    onReorder(next);
  };
  const stop = () => {
    setArmed(null);
    setDragging(null);
    setOver(null);
  };
  const drop = (event: DragEvent, to: number) => {
    event.preventDefault();
    if (dragging !== null) reorder(dragging, to);
    stop();
  };

  return (
    <ul aria-label={label} className={className}>
      {items.map((item, index) => {
        const key = getKey(item);
        const move = (by: -1 | 1) => reorder(index, index + by);
        const grip = (
          <button
            aria-label={`Drag to reorder. Use the up and down arrow keys to move.`}
            className="icon-btn cursor-grab touch-none"
            data-size="small"
            onKeyDown={(event) => {
              if (event.key !== 'ArrowUp' && event.key !== 'ArrowDown') return;
              event.preventDefault();
              move(event.key === 'ArrowUp' ? -1 : 1);
              const target = event.currentTarget;
              requestAnimationFrame(() => (target.isConnected ? target : document.querySelector<HTMLElement>(`[data-sort-key="${key}"] [data-grip]`))?.focus());
            }}
            data-grip=""
            onPointerCancel={stop}
            onPointerDown={() => setArmed(index)}
            onPointerUp={() => setArmed(null)}
            type="button"
          >
            <Icon name="grip" size={16} />
          </button>
        );
        return (
          <li
            className="sortable-item"
            data-dragging={dragging === index}
            data-over={over === index && dragging !== index}
            data-sort-key={key}
            draggable={armed === index}
            key={key}
            onDragEnd={stop}
            onDragOver={(event) => {
              if (dragging === null) return;
              event.preventDefault();
              setOver(index);
            }}
            onDragStart={(event) => {
              event.dataTransfer.effectAllowed = 'move';
              setDragging(index);
            }}
            onDrop={(event) => drop(event, index)}
          >
            {renderItem(item, { index, grip, first: index === 0, last: index === items.length - 1, move })}
          </li>
        );
      })}
    </ul>
  );
}

export function ColorSwatches({ colors, value, onChange, onPreview, label, custom = true }: { colors: string[]; value: string; onChange: (color: string) => void; onPreview?: (color: string | null) => void; label: string; custom?: boolean }) {
  const [draft, setDraft] = useState<string | null>(null);
  const input = useRef<HTMLInputElement>(null);
  const timer = useRef(0);
  const latest = useRef({ draft: '', onChange });
  latest.current.onChange = onChange;
  const shown = draft ?? value;
  const preset = colors.some((color) => color.toLowerCase() === shown.toLowerCase());

  const commit = (color: string) => {
    clearTimeout(timer.current);
    timer.current = 0;
    setDraft(null);
    latest.current.onChange(color);
  };

  useEffect(() => {
    const picker = input.current;
    const settle = () => commit(picker!.value.toUpperCase());
    picker?.addEventListener('change', settle);
    return () => {
      picker?.removeEventListener('change', settle);
      clearTimeout(timer.current);
    };
  }, [custom]);

  return (
    <div aria-label={label} className="flex flex-wrap items-center gap-2" role="group">
      {colors.map((color) => (
        <button aria-label={color} aria-pressed={color.toLowerCase() === shown.toLowerCase()} className="swatch" key={color} onClick={() => commit(color)} style={{ background: color }} type="button" />
      ))}
      {custom && (
        <label className="relative grid size-7 cursor-pointer place-items-center overflow-hidden rounded-full outline outline-1 outline-line" style={{ background: preset || !shown ? 'conic-gradient(red, yellow, lime, aqua, blue, magenta, red)' : shown }} title="Custom colour">
          <input
            aria-label="Custom colour"
            className="absolute inset-0 size-full cursor-pointer opacity-0"
            onBlur={() => {
              setDraft(null);
              onPreview?.(null);
            }}
            onChange={(event) => {
              latest.current.draft = event.target.value.toUpperCase();
              setDraft(latest.current.draft);
              if (onPreview) return onPreview(latest.current.draft);
              timer.current ||= window.setTimeout(() => {
                timer.current = 0;
                latest.current.onChange(latest.current.draft);
              }, 200);
            }}
            ref={input}
            type="color"
            value={/^#[0-9a-f]{6}$/i.test(shown) ? shown : '#ffffff'}
          />
        </label>
      )}
    </div>
  );
}
