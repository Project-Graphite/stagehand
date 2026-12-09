import { useId, useRef, type InputHTMLAttributes, type KeyboardEvent, type ReactNode } from 'react';
import { Icon } from './Icon.tsx';

export function Toggle({ checked, description, disabled = false, favourite, label, onChange }: { checked: boolean; description?: ReactNode; disabled?: boolean; favourite?: string; label: string; onChange: (checked: boolean) => void }) {
  const labelId = useId();
  return (
    <div className={`toggle-row ${disabled ? 'opacity-55' : ''}`} data-fav={favourite} onClick={() => !disabled && onChange(!checked)}>
      <span className="min-w-0">
        <span className="block text-body" id={labelId}>
          {label}
        </span>
        {description && <span className="block text-small text-muted">{description}</span>}
      </span>
      <Switch checked={checked} disabled={disabled} labelledBy={labelId} onChange={onChange} />
    </div>
  );
}

export function Switch({ checked, onChange, disabled, label, labelledBy }: { checked: boolean; onChange: (checked: boolean) => void; disabled?: boolean; label?: string; labelledBy?: string }) {
  return (
    <button
      aria-checked={checked}
      aria-label={label}
      aria-labelledby={labelledBy}
      className="switch"
      disabled={disabled}
      onClick={(event) => {
        event.stopPropagation();
        onChange(!checked);
      }}
      role="switch"
      type="button"
    />
  );
}

export function Checkbox({ checked, onChange, label }: { checked: boolean; onChange: (checked: boolean) => void; label: string }) {
  return (
    <button aria-checked={checked} className="flex items-center gap-2.5 bg-transparent p-0 text-body" onClick={() => onChange(!checked)} role="checkbox" type="button">
      <span aria-hidden="true" className="check" aria-checked={checked}>
        {checked && <Icon name="check" size={13} />}
      </span>
      {label}
    </button>
  );
}

export function Slider({ value, min, max, step, onChange, onCommit, onCancel, label, disabled }: { value: number; min: number; max: number; step: number; onChange?: (value: number) => void; onCommit?: (value: number) => void; onCancel?: () => void; label: string; disabled?: boolean }) {
  const latest = useRef(value);
  const dirty = useRef(false);
  const cancelled = useRef(false);
  const fill = max === min ? 0 : ((value - min) / (max - min)) * 100;
  const commit = () => {
    if (!dirty.current) return;
    dirty.current = false;
    onCommit?.(latest.current);
  };
  const cancel = () => {
    if (!dirty.current || !onCancel) return;
    dirty.current = false;
    cancelled.current = true;
    onCancel();
  };
  return (
    <input
      aria-label={label}
      className="slider"
      disabled={disabled}
      max={max}
      min={min}
      onBlur={commit}
      onChange={(event) => {
        if (cancelled.current) return;
        latest.current = Number(event.target.value);
        dirty.current = true;
        onChange?.(latest.current);
      }}
      onKeyDown={(event) => event.key === 'Escape' && cancel()}
      onKeyUp={commit}
      onPointerCancel={cancel}
      onPointerDown={() => (cancelled.current = false)}
      onPointerUp={() => {
        cancelled.current = false;
        commit();
      }}
      step={step}
      style={{ ['--fill' as string]: `${fill}%` }}
      type="range"
      value={value}
    />
  );
}

export function SegmentedControl<T extends string = string>({ label, options, value, onChange, size = 'small' }: { label: string; options: { value: T; label: ReactNode; favourite?: string }[]; value: T; onChange: (value: T) => void; size?: 'small' | 'large' }) {
  const move = (event: KeyboardEvent<HTMLDivElement>) => {
    const step = event.key === 'ArrowRight' || event.key === 'ArrowDown' ? 1 : event.key === 'ArrowLeft' || event.key === 'ArrowUp' ? -1 : 0;
    if (!step) return;
    event.preventDefault();
    const index = options.findIndex((option) => option.value === value);
    const next = options[(index + step + options.length) % options.length]!;
    onChange(next.value);
    (event.currentTarget.children[options.indexOf(next)] as HTMLElement).focus();
  };
  return (
    <div aria-label={label} className="seg" data-size={size} onKeyDown={move} role="radiogroup">
      {options.map((option) => (
        <button aria-checked={option.value === value} data-fav={option.favourite} key={option.value} onClick={() => onChange(option.value)} role="radio" tabIndex={option.value === value ? 0 : -1} type="button">
          {option.label}
        </button>
      ))}
    </div>
  );
}

export function TextField({ label, error, size = 'medium', className = '', ...rest }: Omit<InputHTMLAttributes<HTMLInputElement>, 'size'> & { label?: string; error?: string; size?: 'small' | 'medium' }) {
  const id = useId();
  return (
    <div className="grid gap-1.5">
      {label && (
        <label className="text-small text-muted" htmlFor={id}>
          {label}
        </label>
      )}
      <input aria-invalid={!!error} className={`field ${className}`} data-size={size} id={id} {...rest} />
      {error && <p className="text-small text-danger">{error}</p>}
    </div>
  );
}

export function TimePicker({ value, onChange, step = 30, size = 'small', ...rest }: { value: string; onChange: (value: string) => void; step?: number; size?: 'small' | 'medium'; 'aria-label'?: string }) {
  return <input aria-label={rest['aria-label']} className="field w-28" data-size={size} onChange={(event) => event.target.value && onChange(event.target.value)} step={step * 60} type="time" value={value} />;
}

export function Kbd({ children }: { children: ReactNode }) {
  return <kbd className="kbd">{children}</kbd>;
}

export function Meter({ value, label }: { value: number; label: string }) {
  return (
    <div aria-label={label} aria-valuemax={100} aria-valuemin={0} aria-valuenow={Math.round(value * 100)} className="meter" role="meter">
      <span style={{ width: `${Math.min(1, Math.max(0, value)) * 100}%` }} />
    </div>
  );
}

export function Badge({ tone = 'muted', children }: { tone?: 'live' | 'wip' | 'accent' | 'muted'; children: ReactNode }) {
  return (
    <span className="badge" data-tone={tone}>
      {children}
    </span>
  );
}

export function Banner({ tone = 'info', title, action, children }: { tone?: 'info' | 'warning' | 'danger'; title?: ReactNode; action?: ReactNode; children?: ReactNode }) {
  return (
    <div className="banner" data-tone={tone} role={tone === 'danger' ? 'alert' : 'status'}>
      <Icon className="mt-0.5 shrink-0 text-(--tone)" name={tone === 'info' ? 'info' : 'warn'} size={16} />
      <div className="grid min-w-0 flex-1 gap-1.5">
        {title && <p className="text-ink">{title}</p>}
        {children && <div className={title ? 'text-muted' : 'text-ink'}>{children}</div>}
      </div>
      {action}
    </div>
  );
}

export function Progress({ label }: { label: string }) {
  return <div aria-label={label} className="meter" role="progressbar"><span className="animate-pulse" style={{ width: '100%' }} /></div>;
}
