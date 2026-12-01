import { Button, ColorSwatches, Dialog, Select, Switch, TextField } from './ui/index.ts';
import { Range } from './Controls.tsx';
import { useActiveLighting } from './LightingLink.tsx';
import { useEffect, useRef, useState } from 'react';
import { host, type ScreenPreview, type ThemeWidget, type WidgetColour, type WidgetSetting } from '../bridge.ts';
import { displayColours } from '../palettes.ts';

const fonts = ['Abril Fatface', 'Agency Gothic bold', 'Agency Gothic condensed', 'Bakerie Smooth', 'Caprasimo', 'Hyperspace Race', 'Noto Sans', 'Noto Sans bold', 'Cubic 11'];
const kinds = ['Reading', 'Wireless reading', 'Date and time', 'Your text', 'Reading', 'Reading with graph', 'Decoration'];

const hex = (colour: WidgetColour | undefined) =>
  colour
    ? `#${[colour.R, colour.G, colour.B]
        .map((part) => part.toString(16).padStart(2, '0'))
        .join('')
        .toUpperCase()}`
    : '';
const paint = (colours: WidgetColour[] | null, value: string) =>
  colours &&
  colours.map((colour) => ({
    A: colour.A,
    R: parseInt(value.slice(1, 3), 16),
    G: parseInt(value.slice(3, 5), 16),
    B: parseInt(value.slice(5, 7), 16),
  }));

function widgetName(widget: ThemeWidget) {
  const source = widget.sources.find((candidate) => candidate.id === widget.setting.DataSourceName);
  return source ? source.label : (kinds[widget.type] ?? 'Widget');
}

function WidgetCard({ widget, onChange }: { widget: ThemeWidget; onChange: (patch: Partial<WidgetSetting>) => void }) {
  const { setting } = widget;
  return (
    <div className="panel grid content-start gap-3 p-3">
      <div className="flex items-center justify-between gap-3">
        <span className="truncate text-body">{widgetName(widget)}</span>
        <Switch checked={setting.Visible} label={`Show ${widgetName(widget)}`} onChange={(Visible) => onChange({ Visible })} />
      </div>
      {setting.Visible && (
        <>
          {widget.sources.length > 1 && (
            <Select
              aria-label="Shows"
              onChange={(DataSourceName) => onChange({ DataSourceName })}
              options={widget.sources.map((source) => ({
                value: source.id,
                label: source.label,
              }))}
              searchable
              size="small"
              value={setting.DataSourceName ?? ''}
            />
          )}
          {widget.type === 3 && <TextField aria-label="Text" maxLength={100} onChange={(event) => onChange({ Text1: event.target.value })} size="small" value={setting.Text1} />}
          <div className="grid grid-cols-[4.5rem_1fr] items-center gap-x-3 gap-y-2.5 text-small text-muted">
            {widget.type !== 6 && (
              <>
                <span>Font</span>
                <Select
                  aria-label="Font"
                  onChange={(font) => onChange({ FontFamiliy: Number(font) })}
                  options={fonts.map((label, index) => ({
                    value: String(index),
                    label,
                  }))}
                  size="small"
                  value={String(setting.FontFamiliy)}
                />
              </>
            )}
            <span>Size</span>
            <Range className="w-full" format={(value) => `${value}%`} label="Size" max={150} min={50} onChange={(ZoomRate) => onChange({ ZoomRate })} step={5} value={setting.ZoomRate} />
            {setting.MainColors && setting.MainColors.length > 0 && (
              <>
                <span>Accent</span>
                <ColorSwatches colors={displayColours} label="Accent colour" onChange={(value) => onChange({ MainColors: paint(setting.MainColors, value) })} value={hex(setting.MainColors[0])} />
              </>
            )}
            {setting.Colors1 && setting.Colors1.length > 0 && (
              <>
                <span>Text</span>
                <ColorSwatches
                  colors={displayColours}
                  label="Text colour"
                  onChange={(value) =>
                    onChange({
                      Colors1: paint(setting.Colors1, value),
                      Colors2: paint(setting.Colors2, value),
                    })
                  }
                  value={hex(setting.Colors1[0])}
                />
              </>
            )}
          </div>
        </>
      )}
    </div>
  );
}

export function CoolerThemeEditor({ id, title, background, onSave, onClose }: { id: string; title: string; background: ScreenPreview | null; onSave: () => void; onClose: () => void }) {
  const [widgets, setWidgets] = useState<ThemeWidget[] | null>(null);
  const [preview, setPreview] = useState<string | null>(null);
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);
  const timers = useRef(new Map<string, number>());
  const latest = useRef(new Map<string, WidgetSetting>());
  const queue = useRef<Promise<unknown>>(Promise.resolve());
  const link = useActiveLighting();

  const show = (loaded: { widgets: ThemeWidget[]; preview: string | null }) => {
    setWidgets(loaded.widgets);
    setPreview(loaded.preview);
  };

  useEffect(() => {
    host.call('screens.cooler.widgets', { id }).then(show, (failure: Error) => setError(failure.message));
    const pending = timers.current;
    return () => pending.forEach((timer) => clearTimeout(timer));
  }, [id]);

  const send = (key: string) => {
    timers.current.delete(key);
    const setting = latest.current.get(key)!;
    queue.current = queue.current
      .then(() => host.call('screens.cooler.widget', { id, setting }))
      .then(
        (url) => url && setPreview(url),
        (failure: Error) => setError(failure.message),
      );
  };

  const change = (patches: Map<string, Partial<WidgetSetting>>) => {
    const next = widgets!.map((widget) =>
      patches.has(widget.key)
        ? {
            ...widget,
            setting: { ...widget.setting, ...patches.get(widget.key) },
          }
        : widget,
    );
    setWidgets(next);
    next
      .filter((widget) => patches.has(widget.key))
      .forEach((widget) => {
        latest.current.set(widget.key, widget.setting);
        clearTimeout(timers.current.get(widget.key));
        timers.current.set(
          widget.key,
          window.setTimeout(() => send(widget.key), 250),
        );
      });
  };

  const changeAll = (patch: (setting: WidgetSetting) => Partial<WidgetSetting>) => change(new Map(widgets!.map((widget) => [widget.key, patch(widget.setting)])));

  const save = async () => {
    setSaving(true);
    [...timers.current.keys()].forEach((key) => {
      clearTimeout(timers.current.get(key));
      send(key);
    });
    await queue.current;
    onSave();
  };

  const reset = () => {
    timers.current.forEach((timer) => clearTimeout(timer));
    timers.current.clear();
    host.call('screens.cooler.theme.reset', { id }).then(show, (failure: Error) => setError(failure.message));
  };

  return (
    <Dialog
      footer={
        <>
          <Button className="mr-auto" disabled={!widgets || saving} onClick={reset} variant="text">
            Back to the layout's defaults
          </Button>
          <Button onClick={onClose}>Cancel</Button>
          <Button disabled={!widgets || saving} onClick={save} variant="primary">
            Save and show
          </Button>
        </>
      }
      onClose={onClose}
      title={`Customise ${title}`}
      width="60rem"
    >
      <div className="grid gap-4">
        <div aria-label="Preview of the theme" className="screen-preview mx-auto w-full max-w-2xl" role="img" style={{ aspectRatio: '2288 / 1080' }}>
          {background?.video ? <video autoPlay key={background.url} loop muted playsInline src={background.url} /> : background && <img alt="" key={background.url} src={background.url} />}
          {preview && <img alt="" className="screen-preview-overlay" src={preview} />}
        </div>
        {error && <p className="text-small text-danger">{error}</p>}
        {!widgets ? (
          !error && <p className="text-small text-muted">Asking L-Connect for the layout's readings…</p>
        ) : widgets.length === 0 ? (
          <p className="text-small text-muted">This layout has nothing to customise.</p>
        ) : (
          <>
            <div className="panel flex flex-wrap items-center gap-x-8 gap-y-3 p-3 text-small text-muted">
              <span className="text-body text-ink">Everything</span>
              <span className="flex items-center gap-3">
                Accent
                <ColorSwatches
                  colors={displayColours}
                  label="Accent colour for everything"
                  onChange={(value) =>
                    changeAll((setting) => ({
                      MainColors: paint(setting.MainColors, value),
                    }))
                  }
                  value=""
                />
              </span>
              <span className="flex items-center gap-3">
                Text
                <ColorSwatches
                  colors={displayColours}
                  label="Text colour for everything"
                  onChange={(value) =>
                    changeAll((setting) => ({
                      Colors1: paint(setting.Colors1, value),
                      Colors2: paint(setting.Colors2, value),
                    }))
                  }
                  value=""
                />
              </span>
              {link.colour && (
                <Button className="ml-auto" onClick={() => changeAll((setting) => ({ MainColors: paint(setting.MainColors, link.colour!) }))} size="small" variant="secondary">
                  <span className="size-2.5 rounded-full" style={{ background: link.colour }} />
                  Use the active lighting
                </Button>
              )}
            </div>
            <div
              className="grid gap-2.5"
              style={{
                gridTemplateColumns: 'repeat(auto-fill, minmax(17rem, 1fr))',
              }}
            >
              {widgets.map((widget) => (
                <WidgetCard key={widget.key} onChange={(patch) => change(new Map([[widget.key, patch]]))} widget={widget} />
              ))}
            </div>
            <p className="text-small text-muted">Moving parts of animated layouts aren't in this preview; they show on the cooler once saved.</p>
          </>
        )}
      </div>
    </Dialog>
  );
}
