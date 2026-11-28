import { useEffect, useLayoutEffect, useRef, useState, type CSSProperties, type HTMLAttributes, type ReactNode, type RefObject } from 'react';
import { createPortal } from 'react-dom';

export function Popover({ anchor, onClose, children, align = 'start', minWidth = true, className = '', ...rest }: { anchor: RefObject<HTMLElement | null>; onClose: () => void; children: ReactNode; align?: 'start' | 'end'; minWidth?: boolean; className?: string } & HTMLAttributes<HTMLDivElement>) {
  const popover = useRef<HTMLDivElement>(null);
  const [style, setStyle] = useState<CSSProperties>({ visibility: 'hidden', position: 'fixed' });

  useLayoutEffect(() => {
    const trigger = anchor.current;
    const element = popover.current;
    if (!trigger || !element) return;
    const place = () => {
      const box = trigger.getBoundingClientRect();
      const height = Math.min(element.scrollHeight, 360);
      const below = window.innerHeight - box.bottom - 12;
      const up = below < height && box.top > below;
      const width = Math.max(element.offsetWidth, minWidth ? box.width : 0);
      const left = align === 'end' ? Math.max(8, box.right - width) : Math.max(8, Math.min(box.left, window.innerWidth - width - 8));
      setStyle({
        position: 'fixed',
        left,
        minWidth: minWidth ? box.width : undefined,
        maxHeight: Math.max(120, Math.min(360, up ? box.top - 12 : below)),
        ...(up ? { bottom: window.innerHeight - box.top + 4 } : { top: box.bottom + 4 }),
      });
    };
    place();
    window.addEventListener('resize', place);
    return () => window.removeEventListener('resize', place);
  }, [anchor, align, minWidth]);

  useEffect(() => {
    const away = (event: PointerEvent) => {
      const target = event.target as Node;
      if (!popover.current?.contains(target) && !anchor.current?.contains(target)) onClose();
    };
    const escape = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.stopPropagation();
        onClose();
        anchor.current?.focus();
      }
    };
    document.addEventListener('pointerdown', away, true);
    document.addEventListener('keydown', escape, true);
    window.addEventListener('blur', onClose);
    return () => {
      document.removeEventListener('pointerdown', away, true);
      document.removeEventListener('keydown', escape, true);
      window.removeEventListener('blur', onClose);
    };
  }, [anchor, onClose]);

  return createPortal(
    <div className={`pop ${className}`} ref={popover} style={style} {...rest}>
      {children}
    </div>,
    document.body,
  );
}
