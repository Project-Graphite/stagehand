import { useRef, useState } from 'react';
import { Icon, type IconName } from './Icon.tsx';
import { Popover } from './Popover.tsx';

export interface MenuItem {
  label: string;
  onSelect: () => void;
  separated?: boolean;
  tone?: 'danger';
  icon?: IconName;
  disabled?: boolean;
}

export function Menu({ items, label, icon = 'more', size = 'medium' }: { items: MenuItem[]; label: string; icon?: IconName; size?: 'small' | 'medium' }) {
  const trigger = useRef<HTMLButtonElement>(null);
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(0);
  const enabled = items.map((item, index) => (item.disabled ? -1 : index)).filter((index) => index >= 0);
  const step = (direction: 1 | -1) => setActive((current) => enabled[Math.max(0, Math.min(enabled.length - 1, enabled.indexOf(current) + direction))] ?? 0);

  return (
    <>
      <button
        aria-expanded={open}
        aria-haspopup="menu"
        aria-label={label}
        className="icon-btn"
        data-size={size}
        onClick={() => {
          setActive(enabled[0] ?? 0);
          setOpen(!open);
        }}
        ref={trigger}
        title={label}
        type="button"
      >
        <Icon name={icon} size={size === 'small' ? 16 : 18} />
      </button>
      {open && (
        <Popover align="end" anchor={trigger} className="min-w-40" minWidth={false} onClose={() => setOpen(false)}>
          <div
            className="outline-none"
            onKeyDown={(event) => {
              if (event.key === 'ArrowDown') step(1);
              else if (event.key === 'ArrowUp') step(-1);
              else return;
              event.preventDefault();
            }}
            ref={(element) => element?.focus({ preventScroll: true })}
            role="menu"
            tabIndex={-1}
          >
            {items.map((item, index) => (
              <div key={item.label}>
                {item.separated && <div className="pop-sep" />}
                <button
                  className="pop-item"
                  data-active={index === active}
                  data-tone={item.tone}
                  disabled={item.disabled}
                  onClick={() => {
                    setOpen(false);
                    item.onSelect();
                  }}
                  onMouseMove={() => setActive(index)}
                  role="menuitem"
                  type="button"
                >
                  <span className="flex items-center gap-2">
                    {item.icon && <Icon name={item.icon} size={14} />}
                    {item.label}
                  </span>
                </button>
              </div>
            ))}
          </div>
        </Popover>
      )}
    </>
  );
}
