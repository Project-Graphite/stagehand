import { PickerDialog, SegmentedControl } from './ui/index.ts';
import { VirtualGrid } from './ui/VirtualGrid.tsx';
import { useEffect, useMemo, useState } from 'react';
import { host, type ScreenTemplate, type TemplateKind } from '../bridge/bridge.ts';
import { fav } from '../utils/favourites.ts';
import { templateLabel } from '../utils/format.ts';

export interface Choice {
  value: string;
  label: string;
}

const fits = [
  { scope: 0, label: 'One screen' },
  { scope: 1, label: 'Across 2' },
  { scope: 2, label: 'Across 3' },
];

const sources = [
  { type: 0, label: 'Data' },
  { type: 1, label: 'Media' },
  { type: 2, label: 'Clock' },
  { type: 3, label: 'Saved' },
];

const favouriteOf = (kind: TemplateKind, item: ScreenTemplate) =>
  kind === 'fan' ? fav.fanTemplate(item.scope, item.id) : kind === 'cooler2d' ? fav.coolerTemplate('2d', item.id) : kind === 'cooler3d' ? fav.coolerTemplate('3d', item.id) : kind === 'theme' ? fav.coolerTemplate('theme', item.id) : undefined;

const tileChrome = 22;
const labelBlock = 28;

function Thumbnail({ item, aspect, current, favourite, width, height, onChoose }: { favourite?: string; item: ScreenTemplate; aspect: number; current: boolean; width: number; height: number; onChoose: () => void }) {
  return (
    <button aria-pressed={current} className="tile" data-fav={favourite} onClick={onChoose} style={{ width, height, alignContent: 'start' }} type="button">
      <span className="grid overflow-hidden rounded-(--radius-mark) bg-paper" style={{ aspectRatio: aspect }}>
        {item.preview && <img alt="" className="size-full object-contain" decoding="async" loading="lazy" src={item.preview} />}
      </span>
      <span className="truncate text-small">{templateLabel(item.id)}</span>
    </button>
  );
}

export function ScreenPicker({ title, kind, current, screens = 1, wide = false, targets, onChoose, onClose }: {
  title: string;
  kind: TemplateKind;
  current: string;
  screens?: number;
  wide?: boolean;
  targets?: Choice[];
  onChoose: (item: ScreenTemplate, target: string) => void;
  onClose: () => void;
}) {
  const [items, setItems] = useState<ScreenTemplate[] | null>(null);
  const [error, setError] = useState('');
  const [query, setQuery] = useState('');
  const [source, setSource] = useState('all');
  const [fit, setFit] = useState('0');
  const [target, setTarget] = useState(targets?.[0]?.value ?? '');

  useEffect(() => {
    host.call('screens.templates', { kind }).then(setItems, (failure: Error) => setError(failure.message));
  }, [kind]);

  const sourceChoices = kind === 'fan' ? sources.filter((choice) => items?.some((item) => item.type === choice.type)) : [];
  const fitChoices = kind === 'fan' ? fits.filter((choice) => choice.scope < screens && items?.some((item) => item.scope === choice.scope)) : [];
  const shown = useMemo(() => {
    const needle = query.trim().toLowerCase();
    return (items ?? []).filter(
      (item) => (kind !== 'fan' || item.scope === Number(fit)) && (source === 'all' || item.type === Number(source)) && `${templateLabel(item.id)} ${item.id}`.toLowerCase().includes(needle),
    );
  }, [items, kind, fit, source, query]);
  const across = kind === 'fan' && Number(fit) > 0;
  const aspect = wide ? 2288 / 1080 : across ? 4 / 3 : 1;

  return (
    <PickerDialog
      filters={
        <>
          {fitChoices.length > 1 && <SegmentedControl label="Fits" onChange={setFit} options={fitChoices.map((choice) => ({ value: String(choice.scope), label: choice.label }))} size="small" value={fit} />}
          {sourceChoices.length > 1 && (
            <SegmentedControl label="Type" onChange={setSource} options={[{ value: 'all', label: 'All' }, ...sourceChoices.map((choice) => ({ value: String(choice.type), label: choice.label }))]} size="small" value={source} />
          )}
          {targets && !across && targets.length > 1 && <SegmentedControl label="Show on" onChange={setTarget} options={targets} size="small" value={target} />}
        </>
      }
      onClose={onClose}
      onQuery={setQuery}
      query={query}
      title={title}
    >
      {across && <p className="text-small text-muted">These span the whole group, so they replace what every screen shows.</p>}
      {error ? (
        <p className="text-small text-danger">{error}</p>
      ) : !items ? (
        <p className="text-small text-muted">Loading…</p>
      ) : shown.length === 0 ? (
        <p className="text-small text-muted">Nothing matches.</p>
      ) : (
        <>
          <p className="text-small text-muted">{shown.length === items.length ? `${items.length} to choose from` : `${shown.length} of ${items.length}`}</p>
          <VirtualGrid
            getKey={(item) => item.id}
            height="min(28rem, 55vh)"
            items={shown}
            label="Templates"
            minWidth={wide ? 210 : 132}
            render={(item, width, height) => (
              <Thumbnail
                aspect={aspect}
                current={item.id === current}
                favourite={favouriteOf(kind, item)}
                height={height}
                item={item}
                onChoose={() => {
                  onChoose(item, target);
                  onClose();
                }}
                width={width}
              />
            )}
            rowHeight={(width) => (width - tileChrome) / aspect + tileChrome + labelBlock}
          />
        </>
      )}
    </PickerDialog>
  );
}
