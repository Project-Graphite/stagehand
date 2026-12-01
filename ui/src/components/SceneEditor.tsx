import { useEffect, useState } from 'react';
import { host, type Backdrop, type Scene, type VisualizerStyle, type WidgetPlacement } from '../bridge.ts';
import { customPatch, designSize, newPlacement, placementsOf, presetPatch, scrimOf, widgetIcons } from '../scenes.ts';
import { useStore } from '../store.tsx';
import { BackgroundEditor } from './BackgroundEditor.tsx';
import { ChoiceField, ColourField, percent, SliderField, SwitchField } from './Field.tsx';
import { ModuleInspector, type Order } from './ModuleInspector.tsx';
import { SceneCanvas, SceneThumb } from './SceneCanvas.tsx';
import { Badge, Button, ColorSwatches, ConfirmDialog, EmptyState, Icon, Menu, OptionGrid, OptionTile, Tabs, TextField } from './ui/index.ts';

type EditorTab = 'modules' | 'background' | 'style' | 'visualizer';

const tabs: { value: EditorTab; label: string }[] = [
  { value: 'modules', label: 'Modules' },
  { value: 'background', label: 'Background' },
  { value: 'style', label: 'Colours' },
  { value: 'visualizer', label: 'Visualizer' },
];
const visualizers: VisualizerStyle[] = ['Off', 'Bars', 'Mirror', 'Wave', 'Ribbon'];
const backdropKeys = ['Background', 'MediaPath', 'MediaZoom', 'MediaFocusX', 'MediaFocusY', 'WallpaperFile', 'Blur', 'Brightness', 'Saturation'] as const;

function VisualizerGlyph({ style }: { style: VisualizerStyle }) {
  const bars = Array.from({ length: 14 }, (_, index) => 0.25 + 0.75 * Math.abs(Math.sin(index * 1.7 + 1)));
  return (
    <svg aria-hidden="true" className="h-9 w-full text-accent" preserveAspectRatio="none" viewBox="0 0 56 24">
      {style === 'Off' && <path d="M4 12h48" fill="none" opacity="0.3" stroke="currentColor" strokeLinecap="round" strokeWidth="2" />}
      {style === 'Bars' && bars.map((height, index) => <rect fill="currentColor" height={height * 20} key={index} rx="1" width="2.4" x={2 + index * 3.9} y={22 - height * 20} />)}
      {style === 'Mirror' && bars.map((height, index) => <rect fill="currentColor" height={height * 20} key={index} rx="1" width="2.4" x={2 + index * 3.9} y={12 - height * 10} />)}
      {style === 'Wave' && <path d="M2 14c5-12 9-12 13 0s9 12 13 0 9-12 13 0 7 8 13 0" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="2" />}
      {style === 'Ribbon' && <path d="M2 16c6-10 10-10 14 0s9 8 14 0 10-10 14-2 6 6 10 0v8H2z" fill="currentColor" opacity="0.75" />}
    </svg>
  );
}

function NameField({ scene, onChange }: { scene: Scene; onChange: (name: string) => void }) {
  const [draft, setDraft] = useState(scene.Name);
  useEffect(() => setDraft(scene.Name), [scene.Id, scene.Name]);
  return <TextField aria-label="Scene name" onBlur={() => draft.trim() && draft !== scene.Name && onChange(draft.trim())} onChange={(event) => setDraft(event.target.value)} onKeyDown={(event) => event.key === 'Enter' && event.currentTarget.blur()} size="small" value={draft} />;
}

function VisualizerTab({ scene, edit }: { scene: Scene; edit: (patch: Partial<Scene>) => void }) {
  const colour = scene.VisualizerColor === '' ? 'Accent' : scene.VisualizerColor === 'Cover' ? 'Cover' : 'Custom';
  return (
    <div className="grid gap-4">
      <OptionGrid min="7rem">
        {visualizers.map((style) => (
          <OptionTile key={style} label={style === 'Off' ? 'None' : style} onSelect={() => edit({ Visualizer: style })} selected={scene.Visualizer === style}>
            <VisualizerGlyph style={style} />
          </OptionTile>
        ))}
      </OptionGrid>
      {scene.Visualizer === 'Off' ? (
        <p className="text-small text-muted">Choose a style to have the music move behind the widgets.</p>
      ) : (
        <div className="grid gap-0.5 border-t border-line-soft pt-3">
          <ChoiceField
            label="Colour"
            onChange={(next) => edit({ VisualizerColor: next === 'Accent' ? '' : next === 'Cover' ? 'Cover' : '#E8B84B' })}
            options={[{ value: 'Accent', label: 'Scene accent' }, { value: 'Cover', label: 'From cover' }, { value: 'Custom', label: 'Custom' }]}
            value={colour}
          />
          {colour === 'Custom' && (
            <div className="flex justify-end py-1">
              <ColorSwatches colors={['#FFFFFF', '#FFD27A', '#FF5C8A', '#C58BFF', '#6EA8FF', '#4FE3C1']} label="Visualizer colour" onChange={(VisualizerColor) => edit({ VisualizerColor })} value={scene.VisualizerColor} />
            </div>
          )}
          <SliderField format={percent} label="Opacity" max={1} min={0.1} onChange={(VisualizerOpacity) => edit({ VisualizerOpacity })} step={0.05} value={scene.VisualizerOpacity} />
          <SliderField format={percent} label="Height" max={2} min={0.3} onChange={(VisualizerHeight) => edit({ VisualizerHeight })} step={0.05} value={scene.VisualizerHeight} />
          <ChoiceField label="Position" onChange={(VisualizerPosition) => edit({ VisualizerPosition })} options={[{ value: 'Bottom', label: 'Bottom' }, { value: 'Top', label: 'Top' }]} value={scene.VisualizerPosition} />
        </div>
      )}
    </div>
  );
}

export function SceneEditor({ scene, onOpen, onClose }: { scene: Scene; onOpen: (id: string) => void; onClose: () => void }) {
  const { settings, update, setSettings, app } = useStore();
  const [tab, setTab] = useState<EditorTab>('modules');
  const [deleting, setDeleting] = useState(false);
  const placements = placementsOf(scene, app.layouts, designSize(app.lyricsScreen));
  const [picked, setPicked] = useState('');
  const index = Math.max(0, placements.findIndex((item) => item.Widget === picked));
  const selected = placements[index];
  const edit = (patch: Partial<Scene>) => update({ Scenes: settings.Scenes.map((candidate) => (candidate.Id === scene.Id ? { ...candidate, ...patch } : candidate)) });
  const place = (next: WidgetPlacement[]) => edit(customPatch(scene, app.layouts, next));
  const reorder = (order: Order) => {
    const rest = placements.filter((_, position) => position !== index);
    const to = order === 'back' ? 0 : order === 'front' ? rest.length : order === 'backward' ? index - 1 : index + 1;
    place([...rest.slice(0, to), placements[index]!, ...rest.slice(to)]);
  };
  const showing = settings.SceneOverride === scene.Id;

  const duplicate = () => {
    const created: Scene = { ...structuredClone(scene), Id: `s${Date.now()}`, Name: `${scene.Name} copy` };
    update({ Scenes: [...settings.Scenes, created] });
    onOpen(created.Id);
  };

  const remove = () => {
    const rest = settings.Scenes.filter((candidate) => candidate.Id !== scene.Id);
    const first = rest[0]!.Id;
    update({
      Scenes: rest,
      SceneMusic: settings.SceneMusic === scene.Id ? first : settings.SceneMusic,
      SceneIdle: settings.SceneIdle === scene.Id ? first : settings.SceneIdle,
      SceneOverride: settings.SceneOverride === scene.Id ? '' : settings.SceneOverride,
    });
    setDeleting(false);
    onClose();
  };

  const useOwnBackground = (own: boolean) => edit(own ? { UseSharedBackground: false, ...Object.fromEntries(backdropKeys.map((key) => [key, settings.Backdrop[key]])) } : { UseSharedBackground: true });

  return (
    <div className="grid gap-5">
      <div className="flex flex-wrap items-center gap-3">
        <Button icon="chevron-left" onClick={onClose} size="small" variant="text">
          Screen
        </Button>
        <div className="w-60">
          <NameField onChange={(Name) => edit({ Name })} scene={scene} />
        </div>
        <div className="ml-auto flex items-center gap-2">
          <Button
            icon="monitor"
            onClick={async () => setSettings(await host.call('scene.apply', { id: showing ? '' : scene.Id }))}
            size="small"
            variant="secondary"
          >
            {showing ? 'Back to automatic' : 'Show on screen'}
          </Button>
          <Menu items={[{ label: 'Duplicate', icon: 'copy', onSelect: duplicate }, { label: 'Delete', icon: 'trash', tone: 'danger', separated: true, disabled: settings.Scenes.length < 2, onSelect: () => setDeleting(true) }]} label="Scene actions" />
        </div>
      </div>

      <div className="grid gap-2">
        <SceneCanvas onChange={place} onSelect={setPicked} scene={scene} selected={selected?.Widget ?? ''} />
        <p className="text-micro text-muted">Drag a module to move it and its handles to resize it. Modules snap to the edges, the centre and each other; hold Alt to place freely. Arrow keys nudge the selected module, Shift moves 10 px.</p>
      </div>

      <Tabs label="Scene settings" onChange={setTab} tabs={tabs} value={tab} />

      {tab === 'modules' && (
        <div className="grid items-start gap-5" style={{ gridTemplateColumns: 'minmax(0,1fr) minmax(0,23rem)' }}>
          <div className="grid gap-5">
            <div className="grid gap-2.5">
              <h3 className="text-h3">Modules</h3>
              <OptionGrid min="8.5rem">
                {app.widgets.map((widget) => {
                  const used = placements.some((item) => item.Widget === widget.id);
                  return (
                    <OptionTile
                      key={widget.id}
                      label={
                        <span className="flex items-center justify-between gap-2">
                          {widget.label}
                          {used ? <Icon className="text-accent" name="check" size={14} /> : <Icon className="text-faint" name="plus" size={14} />}
                        </span>
                      }
                      onSelect={() => {
                        if (used) return setPicked(widget.id);
                        place([...placements, newPlacement(widget.id)]);
                        setPicked(widget.id);
                      }}
                      selected={used && widget.id === selected?.Widget}
                    >
                      <span className="grid size-8 place-items-center rounded-field bg-raised text-muted">
                        <Icon name={widgetIcons[widget.id] ?? 'square'} size={16} />
                      </span>
                    </OptionTile>
                  );
                })}
              </OptionGrid>
            </div>
            <div className="grid gap-2.5">
              <div className="flex items-center gap-2">
                <h3 className="text-h3">Starting points</h3>
                {scene.Layout === 'Custom' && <Badge tone="accent">Custom layout</Badge>}
                <span className="text-micro text-muted">Picking one replaces the layout.</span>
              </div>
              <OptionGrid min="11rem">
                {app.layouts.map((preset) => (
                  <OptionTile key={preset.id} label={preset.name} onSelect={() => edit(presetPatch(preset))} selected={scene.Layout === preset.id}>
                    <SceneThumb scene={{ ...scene, ...presetPatch(preset) }} />
                  </OptionTile>
                ))}
              </OptionGrid>
            </div>
          </div>
          <div className="panel p-4">
            {selected ? (
              <ModuleInspector
                first={index === 0}
                item={selected}
                last={index === placements.length - 1}
                onOptions={(patch) => edit({ Options: { ...scene.Options, ...patch } })}
                onOrder={reorder}
                onPlacement={(patch) => place(placements.map((item, position) => (position === index ? { ...item, ...patch } : item)))}
                onRemove={() => place(placements.filter((_, position) => position !== index))}
                onScene={edit}
                scene={scene}
              />
            ) : (
              <EmptyState icon="plus" title="No modules yet">
                Add one from the list. This scene shows only the background until you do.
              </EmptyState>
            )}
          </div>
        </div>
      )}

      {tab === 'background' && (
        <div className="grid gap-5">
          <div className="panel grid gap-4 p-4">
            <SwitchField checked={scene.UseSharedBackground} hint="Every scene uses the background from the Screen page unless it has its own." label="Use the shared background" onChange={(shared) => useOwnBackground(!shared)} />
            {!scene.UseSharedBackground && <BackgroundEditor onChange={(patch: Partial<Backdrop>) => edit(patch)} value={scene} />}
          </div>
          <div className="panel grid gap-0.5 p-4">
            <SliderField format={percent} hint="Darkens the background so the modules stay readable." label="Dimming" max={1.5} min={0} onChange={(Dim) => edit({ Dim })} step={0.05} value={scene.Dim} />
            <ChoiceField
              hint="How the dimming is spread over the screen."
              label="Dimming shape"
              onChange={(Scrim) => edit({ ...customPatch(scene, app.layouts, placements), Scrim })}
              options={[{ value: 'Gradient', label: 'Gradient' }, { value: 'Flat', label: 'Even' }, { value: 'None', label: 'None' }]}
              value={scrimOf(scene, app.layouts)}
            />
          </div>
        </div>
      )}

      {tab === 'style' && (
        <div className="panel grid gap-0.5 p-4">
          <ColourField hint="Clock, titles and numbers in this scene." label="Text colour" onChange={(TextColor) => edit({ TextColor })} value={scene.TextColor} autoLabel="Default" />
          <ColourField hint="Used for the highlighted lyric line and the visualizer. Automatic follows the album cover." label="Accent colour" onChange={(Accent) => edit({ Accent })} value={scene.Accent} />
        </div>
      )}

      {tab === 'visualizer' && (
        <div className="panel p-4">
          <VisualizerTab edit={edit} scene={scene} />
        </div>
      )}

      {deleting && (
        <ConfirmDialog confirmLabel="Delete scene" onClose={() => setDeleting(false)} onConfirm={async () => remove()} title={`Delete ${scene.Name}?`}>
          <p>Anything that used this scene switches to another one.</p>
        </ConfirmDialog>
      )}
    </div>
  );
}
