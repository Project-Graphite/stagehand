import { useCallback, useEffect, useState } from 'react';
import { useStore } from '../shared/store/store.tsx';
import { ContextMenu } from '../shared/components/ui/ContextMenu.tsx';

const typing = 'textarea, [contenteditable="true"], input:is(:not([type]), [type="text"], [type="search"], [type="number"], [type="email"], [type="url"], [type="password"], [type="tel"])';

export function FavouriteMenu() {
  const { settings, update } = useStore();
  const [open, setOpen] = useState<{ id: string; x: number; y: number } | null>(null);
  const close = useCallback(() => setOpen(null), []);

  useEffect(() => {
    const onContextMenu = (event: MouseEvent) => {
      if ((event.target as Element).closest(typing)) return;
      event.preventDefault();
      const id = (event.target as Element).closest<HTMLElement>('[data-fav]')?.dataset.fav;
      setOpen(id ? { id, x: event.clientX, y: event.clientY } : null);
    };
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key !== 'ContextMenu' && !(event.shiftKey && event.key === 'F10')) return;
      const element = document.activeElement?.closest<HTMLElement>('[data-fav]');
      if (!element) return;
      event.preventDefault();
      const box = element.getBoundingClientRect();
      setOpen({ id: element.dataset.fav!, x: box.left + 16, y: box.bottom - 8 });
    };
    document.addEventListener('contextmenu', onContextMenu);
    document.addEventListener('keydown', onKeyDown);
    return () => {
      document.removeEventListener('contextmenu', onContextMenu);
      document.removeEventListener('keydown', onKeyDown);
    };
  }, []);

  if (!open) return null;
  const favourite = settings.Favourites.includes(open.id);
  return (
    <ContextMenu
      items={[
        {
          label: favourite ? 'Remove from favourites' : 'Add to favourites',
          icon: 'star',
          onSelect: () => update({ Favourites: favourite ? settings.Favourites.filter((id) => id !== open.id) : [...settings.Favourites, open.id] }),
        },
      ]}
      label="Actions"
      onClose={close}
      x={open.x}
      y={open.y}
    />
  );
}
