import { Button, Dialog, SegmentedControl, TextField } from './ui/index.ts';
import { useEffect, useState } from 'react';
import { host, type WallpaperItem, type WallpaperList } from '../bridge.ts';
import { fav } from '../favourites.ts';

function Preview({ item }: { item: WallpaperItem }) {
  return item.preview ? <img alt="" loading="lazy" src={item.preview} /> : <span className="wallpaper-blank" />;
}

export function Chooser({ list, value, note, onChoose, onClose }: { list: WallpaperItem[]; value: string; note?: (item: WallpaperItem) => string | null; onChoose: (file: string) => void; onClose: () => void }) {
  const [query, setQuery] = useState('');
  const [type, setType] = useState('all');
  const types = [...new Set(list.map((item) => item.type))].sort();
  const shown = list.filter((item) => (type === 'all' || item.type === type) && item.title.toLowerCase().includes(query.trim().toLowerCase()));

  return (
    <Dialog onClose={onClose} title="Choose a wallpaper">
      <div className="grid gap-4">
        <div className="flex flex-wrap items-end gap-3">
          <div className="min-w-56 flex-1">
            <TextField autoFocus label="Search" onChange={(event) => setQuery(event.target.value)} value={query} />
          </div>
          {types.length > 1 && (
            <SegmentedControl
              label="Type"
              onChange={setType}
              options={[{ value: 'all', label: 'All' }, ...types.map((value) => ({ value, label: value.charAt(0).toUpperCase() + value.slice(1) }))]}
              value={type}
            />
          )}
        </div>
        {shown.length === 0 ? (
          <p className="text-small text-muted">No wallpapers match.</p>
        ) : (
          <div className="grid grid-cols-2 gap-3 sm:grid-cols-3">
            {shown.map((item) => (
              <button
                aria-pressed={item.file === value}
                className="wallpaper-card"
                data-fav={fav.wallpaper(item.file)}
                key={item.file}
                onClick={() => {
                  onChoose(item.file);
                  onClose();
                }}
                type="button"
              >
                <Preview item={item} />
                <span className="truncate text-small text-ink">{item.title}</span>
                <span className="text-micro text-muted">{note?.(item) ?? item.type}</span>
              </button>
            ))}
          </div>
        )}
      </div>
    </Dialog>
  );
}

export function WallpaperPicker({ value, onChange }: { value: string; onChange: (file: string) => void }) {
  const [list, setList] = useState<WallpaperList | null>(null);
  const [choosing, setChoosing] = useState(false);

  useEffect(() => {
    host.call('wallpaper.list').then(setList);
  }, []);

  if (!list) return <p className="text-small text-muted">Looking for wallpapers…</p>;
  if (!list.available) return <p className="text-small text-muted">Wallpaper Engine wasn't found in your Steam libraries.</p>;
  if (list.items.length === 0) return <p className="text-small text-muted">Wallpaper Engine has no wallpapers installed yet.</p>;
  const chosen = list.items.find((item) => item.file === value);

  return (
    <div className="flex flex-wrap items-center gap-4">
      <div className="wallpaper-chosen">
        {chosen ? <Preview item={chosen} /> : <span className="wallpaper-blank" />}
      </div>
      <div className="grid min-w-0 flex-1 gap-1">
        <p className="truncate text-body text-ink">{chosen ? chosen.title : 'No wallpaper chosen'}</p>
        <p className="text-small text-muted">{chosen ? `${chosen.type} · ${list.items.length} wallpapers installed` : `${list.items.length} wallpapers installed`}</p>
      </div>
      <Button onClick={() => setChoosing(true)} variant="secondary">
        {chosen ? 'Change' : 'Choose wallpaper'}
      </Button>
      {choosing && <Chooser list={list.items} onChoose={onChange} onClose={() => setChoosing(false)} value={value} />}
    </div>
  );
}
