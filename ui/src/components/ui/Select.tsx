import { useId, useMemo, useRef, useState } from 'react';
import { Icon } from './Icon.tsx';
import { Popover } from './Popover.tsx';

export interface Option<T extends string> {
  value: T;
  label: string;
}

export function Select<T extends string = string>({ options, value, onChange, placeholder = 'Choose…', label, size = 'medium', disabled, searchable, className = '', ...rest }: {
  options: Option<T>[];
  value: T | '';
  onChange: (value: T) => void;
  placeholder?: string;
  label?: string;
  size?: 'small' | 'medium';
  disabled?: boolean;
  searchable?: boolean;
  className?: string;
  'aria-label'?: string;
}) {
  const trigger = useRef<HTMLButtonElement>(null);
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [active, setActive] = useState(0);
  const id = useId();
  const shown = useMemo(() => (query ? options.filter((option) => option.label.toLowerCase().includes(query.toLowerCase())) : options), [options, query]);
  const current = options.find((option) => option.value === value);

  const show = () => {
    setQuery('');
    setActive(Math.max(0, options.findIndex((option) => option.value === value)));
    setOpen(true);
  };
  const close = () => setOpen(false);
  const choose = (option: Option<T> | undefined) => {
    if (!option) return;
    close();
    trigger.current?.focus();
    if (option.value !== value) onChange(option.value);
  };
  const keys = (event: React.KeyboardEvent) => {
    if (event.key === 'ArrowDown') setActive((index) => Math.min(shown.length - 1, index + 1));
    else if (event.key === 'ArrowUp') setActive((index) => Math.max(0, index - 1));
    else if (event.key === 'Enter') choose(shown[active]);
    else return;
    event.preventDefault();
  };

  const button = (
    <button
      aria-controls={open ? id : undefined}
      aria-expanded={open}
      aria-haspopup="listbox"
      aria-label={rest['aria-label'] ?? label}
      className={`field flex items-center justify-between gap-2 text-left ${className}`}
      data-size={size}
      disabled={disabled}
      onClick={() => (open ? close() : show())}
      onKeyDown={(event) => {
        if (!open && (event.key === 'ArrowDown' || event.key === 'ArrowUp')) {
          event.preventDefault();
          show();
        }
      }}
      ref={trigger}
      type="button"
    >
      <span className={`truncate ${current ? '' : 'text-faint'}`}>{current?.label ?? placeholder}</span>
      <Icon className="shrink-0 text-muted" name="chevron-down" size={14} />
    </button>
  );

  return (
    <>
      {label ? (
        <div className="grid gap-1.5">
          <span className="text-small text-muted">{label}</span>
          {button}
        </div>
      ) : (
        button
      )}
      {open && (
        <Popover anchor={trigger} onClose={close}>
          {searchable && (
            <input
              aria-label="Search"
              autoFocus
              className="field mb-1"
              data-size="small"
              onChange={(event) => {
                setQuery(event.target.value);
                setActive(0);
              }}
              onKeyDown={keys}
              placeholder="Search"
              value={query}
            />
          )}
          <div className="outline-none" id={id} onKeyDown={keys} ref={(element) => (searchable ? undefined : element?.focus({ preventScroll: true }))} role="listbox" tabIndex={-1}>
            {shown.length === 0 && <p className="px-2.5 py-2 text-small text-muted">Nothing matches.</p>}
            {shown.map((option, index) => (
              <button
                aria-selected={option.value === value}
                className="pop-item"
                data-active={index === active}
                key={option.value}
                onClick={() => choose(option)}
                onMouseMove={() => setActive(index)}
                ref={(element) => {
                  if (index === active) element?.scrollIntoView({ block: 'nearest' });
                }}
                role="option"
                tabIndex={-1}
                type="button"
              >
                <span className="truncate">{option.label}</span>
                {option.value === value && <Icon name="check" size={14} />}
              </button>
            ))}
          </div>
        </Popover>
      )}
    </>
  );
}
