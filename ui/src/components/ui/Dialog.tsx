import { useEffect, useId, useRef, type ReactNode } from 'react';
import { createPortal } from 'react-dom';
import { Button, IconButton } from './Button.tsx';

const focusable = 'a[href],button:not(:disabled),input:not(:disabled),select:not(:disabled),textarea:not(:disabled),[tabindex]:not([tabindex="-1"])';

export function Dialog({ title, onClose, children, footer, width = '36rem' }: { title: string; onClose: () => void; children: ReactNode; footer?: ReactNode; width?: string }) {
  const panel = useRef<HTMLDivElement>(null);
  const titleId = useId();

  useEffect(() => {
    const previous = document.activeElement as HTMLElement | null;
    const element = panel.current!;
    if (!element.contains(document.activeElement)) (element.querySelector<HTMLElement>('input,textarea') ?? element.querySelector<HTMLElement>(focusable) ?? element).focus();
    const keys = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !document.querySelector('.pop')) {
        event.stopPropagation();
        onClose();
      }
      if (event.key !== 'Tab') return;
      const items = [...element.querySelectorAll<HTMLElement>(focusable)];
      if (items.length === 0) return event.preventDefault();
      const first = items[0]!;
      const last = items[items.length - 1]!;
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };
    document.addEventListener('keydown', keys);
    return () => {
      document.removeEventListener('keydown', keys);
      previous?.focus();
    };
  }, [onClose]);

  return createPortal(
    <div className="scrim" onPointerDown={(event) => event.target === event.currentTarget && onClose()}>
      <div aria-labelledby={titleId} aria-modal="true" className="dialog" ref={panel} role="dialog" style={{ ['--dialog-width' as string]: width }} tabIndex={-1}>
        <div className="flex items-center justify-between gap-4 border-b border-line-soft px-5 py-3">
          <h2 className="text-h2" id={titleId}>
            {title}
          </h2>
          <IconButton icon="x" label="Close" onClick={onClose} size="small" />
        </div>
        <div className="min-h-0 flex-1 overflow-y-auto px-5 py-4">{children}</div>
        {footer && <div className="flex justify-end gap-2 border-t border-line-soft px-5 py-3">{footer}</div>}
      </div>
    </div>,
    document.body,
  );
}

export function ConfirmDialog({ title, children, confirmLabel, onConfirm, onClose, tone }: { title: string; children: ReactNode; confirmLabel: string; onConfirm: () => void | Promise<void>; onClose: () => void; tone?: 'danger' }) {
  return (
    <Dialog
      footer={
        <>
          <Button onClick={onClose}>Cancel</Button>
          <Button
            onClick={async () => {
              await onConfirm();
              onClose();
            }}
            variant={tone === 'danger' ? 'danger' : 'primary'}
          >
            {confirmLabel}
          </Button>
        </>
      }
      onClose={onClose}
      title={title}
      width="28rem"
    >
      <div className="text-small text-muted">{children}</div>
    </Dialog>
  );
}
