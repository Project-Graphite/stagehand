import './history.css';
import { useEffect, useState } from 'react';
import { useStore } from '../shared/store/store.tsx';
import { Button, Menu } from '../shared/components/ui/index.ts';

const typing = 'textarea, [contenteditable="true"], input:is(:not([type]), [type="text"], [type="search"], [type="number"], [type="email"], [type="url"], [type="password"], [type="tel"])';
const toastSeconds = 6;

export function HistoryMenu() {
  const { undo, undoLabel, revert, revertCount } = useStore();
  return (
    <Menu
      icon="undo"
      items={[
        { label: undoLabel ? `Undo ${undoLabel}` : 'Nothing to undo', onSelect: undo, disabled: !undoLabel, icon: 'undo' },
        { label: revertCount ? `Revert to saved when this window opened (${revertCount})` : 'Nothing changed since this window opened', onSelect: revert, disabled: !revertCount, separated: true },
      ]}
      label="Undo and revert"
    />
  );
}

export function UndoToast() {
  const { toast, dismissToast, undo, undoLabel } = useStore();
  const [leaving, setLeaving] = useState(false);

  useEffect(() => {
    if (!toast) return;
    setLeaving(false);
    const leave = window.setTimeout(() => setLeaving(true), toastSeconds * 1000);
    return () => clearTimeout(leave);
  }, [toast?.id]);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (!(event.ctrlKey || event.metaKey) || event.shiftKey || event.altKey || event.key.toLowerCase() !== 'z' || (event.target as Element).closest(typing) || !undoLabel) return;
      event.preventDefault();
      undo();
    };
    document.addEventListener('keydown', onKeyDown);
    return () => document.removeEventListener('keydown', onKeyDown);
  }, [undo, undoLabel]);

  if (!toast) return null;
  return (
    <div className="toast" data-leaving={leaving} key={toast.id} onAnimationEnd={(event) => leaving && event.target === event.currentTarget && dismissToast()} role="status">
      <span className="text-small">{toast.message}</span>
      {toast.canUndo && (
        <Button onClick={undo} size="small" variant="text">
          Undo
        </Button>
      )}
    </div>
  );
}
