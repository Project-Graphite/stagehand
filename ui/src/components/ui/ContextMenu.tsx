import { useEffect, useLayoutEffect, useRef, useState, type CSSProperties } from 'react';
import { createPortal } from 'react-dom';
import { Icon } from './Icon.tsx';
import type { MenuItem } from './Menu.tsx';

export function ContextMenu({ x, y, items, label, onClose }: { x: number; y: number; items: MenuItem[]; label: string; onClose: () => void }) {
  const menu = useRef<HTMLDivElement>(null);
  const [style, setStyle] = useState<CSSProperties>({ position: 'fixed', left: x, top: y, opacity: 0 });
  const [active, setActive] = useState(0);

  const restore = useRef(document.activeElement as HTMLElement | null);

  useLayoutEffect(() => {
    const box = menu.current!.getBoundingClientRect();
    setStyle({ position: 'fixed', left: Math.max(8, Math.min(x, window.innerWidth - box.width - 8)), top: Math.max(8, Math.min(y, window.innerHeight - box.height - 8)) });
    menu.current!.focus({ preventScroll: true });
  }, [x, y]);

  useEffect(() => {
    const away = (event: PointerEvent) => {
      if (!menu.current?.contains(event.target as Node)) onClose();
    };
    document.addEventListener('pointerdown', away, true);
    window.addEventListener('blur', onClose);
    window.addEventListener('resize', onClose);
    window.addEventListener('wheel', onClose, { passive: true });
    return () => {
      document.removeEventListener('pointerdown', away, true);
      window.removeEventListener('blur', onClose);
      window.removeEventListener('resize', onClose);
      window.removeEventListener('wheel', onClose);
      if (restore.current?.isConnected) restore.current.focus({ preventScroll: true });
    };
  }, [onClose]);

  return createPortal(
    <div
      aria-label={label}
      className="pop min-w-48 outline-none"
      onContextMenu={(event) => event.preventDefault()}
      onKeyDown={(event) => {
        if (event.key === 'Escape') onClose();
        else if (event.key === 'Enter' || event.key === ' ') {
          const chosen = items[active];
          if (!chosen || chosen.disabled) return;
          onClose();
          chosen.onSelect();
        } else if (event.key === 'ArrowDown') setActive((active + 1) % items.length);
        else if (event.key === 'ArrowUp') setActive((active + items.length - 1) % items.length);
        else return;
        event.preventDefault();
        event.stopPropagation();
      }}
      ref={menu}
      role="menu"
      style={style}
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
              onClose();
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
    </div>,
    document.body,
  );
}
