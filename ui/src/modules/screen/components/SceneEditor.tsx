import { useEffect, useState, type CSSProperties } from 'react';
import { host, type Backdrop, type LayoutInfo, type Scene, type ScreenStyle, type VisualizerStyle, type WidgetPlacement } from '../../../shared/bridge/bridge.ts';
import { followsLighting, profileColours } from '../../../shared/utils/lighting.ts';
import { displayColours } from '../../../shared/constants/palettes.ts';
import { customPatch, designSize, newPlacement, placementsOf, presetPatch, scrimOf, widgetIcons, withoutScene } from '../../../shared/utils/scenes.ts';
import { useLive, useStore } from '../../../shared/store/store.tsx';
import { BackgroundEditor } from './BackgroundEditor.tsx';
import { Range } from '../../../shared/components/Controls.tsx';
import { EffectStrip } from '../../../shared/components/EffectStrip.tsx';
import { percent } from './Field.tsx';
import { LinkedBadge, useActiveLighting } from '../../../shared/components/LightingLink.tsx';
import { ModuleInspector } from './ModuleInspector.tsx';
import { SyncStrip } from '../../../shared/components/MusicSyncPanel.tsx';
import { SceneCanvas, SceneThumb } from '../../../shared/components/SceneCanvas.tsx';
import { Badge, Button, ColorSwatches, ConfirmDialog, Disclosure, EmptyState, Icon, IconButton, Kbd, Menu, Note, OptionGrid, OptionTile, Row, SectionHeading, SegmentedControl, SortableList, Switch, TabPanel, Tabs, TextField, Toggle } from '../../../shared/components/ui/index.ts';

type EditorTab = 'modules' | 'background' | 'style' | 'visualizer';

const tabs: { value: EditorTab; label: string }[] = [
  { value: 'modules', label: 'Modules' },
  { value: 'background', label: 'Background' },
  { value: 'style', label: 'Look and lighting' },
  { value: 'visualizer', label: 'Visualizer' },
];
const screenStyles: { value: ScreenStyle; label: string; hint: string }[] = [
  { value: 'Default', label: 'Default', hint: 'Quiet glass over the background.' },
  { value: 'Ember', label: 'Ember', hint: 'Warm cards and drifting embers.' },
  { value: 'Cyber', label: 'Cyber', hint: 'Neon edges over a moving grid.' },
];
const visualizers: VisualizerStyle[] = ['Off', 'Bars', 'Mirror', 'Wave', 'Ribbon'];
const backdropKeys = ['Background', 'MediaPath', 'MediaZoom', 'MediaFocusX', 'MediaFocusY', 'WallpaperFile', 'Blur', 'Brightness', 'Saturation'] as const;
const hatch = 'repeating-linear-gradient(135deg, var(--color-line) 0 6px, var(--color-line-soft) 6px 12px)';

const chip = (background: string) => ({ ['--chip' as string]: background }) as CSSProperties;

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
  const colour = scene.VisualizerColor === '' ? 'Accent' : scene.VisualizerColor === 'Cover' ? 'Cover' : scene.VisualizerColor === followsLighting ? followsLighting : 'Custom';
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
        <p className="text-small text-muted">Choose a style to have the music move behind the modules.</p>
      ) : (
        <div className="panel-rows">
          <Row label="Colour">
            <SegmentedControl
              label="Visualizer colour"
              onChange={(next) => edit({ VisualizerColor: next === 'Accent' ? '' : next === 'Custom' ? displayColours[1]! : next })}
              options={[
                { value: 'Accent', label: 'Scene accent' },
                { value: 'Cover', label: 'From cover' },
                { value: followsLighting, label: 'Active lighting' },
                { value: 'Custom', label: 'Custom' },
              ]}
              value={colour}
            />
          </Row>
          {colour === 'Custom' && (
            <Row label="Custom colour">
              <ColorSwatches colors={displayColours} label="Visualizer colour" onChange={(VisualizerColor) => edit({ VisualizerColor })} value={scene.VisualizerColor} />
            </Row>
          )}
          <Row label="Opacity">
            <Range format={percent} label="Opacity" max={1} min={0.1} onChange={(VisualizerOpacity) => edit({ VisualizerOpacity })} step={0.05} value={scene.VisualizerOpacity} />
          </Row>
          <Row label="Height">
            <Range format={percent} label="Height" max={2} min={0.3} onChange={(VisualizerHeight) => edit({ VisualizerHeight })} step={0.05} value={scene.VisualizerHeight} />
          </Row>
          <Row label="Position">
            <SegmentedControl label="Position" onChange={(VisualizerPosition) => edit({ VisualizerPosition })} options={[{ value: 'Bottom', label: 'Bottom' }, { value: 'Top', label: 'Top' }]} value={scene.VisualizerPosition} />
          </Row>
        </div>
      )}
    </div>
  );
}

function LookTab({ scene, edit }: { scene: Scene; edit: (patch: Partial<Scene>) => void }) {
  const { lighting } = useLive();
  const link = useActiveLighting();
  const profile = lighting?.profiles.find((candidate) => candidate.Id === lighting.activeProfile);
  const lightingChip = profile && link.colour ? `linear-gradient(90deg, ${profileColours(profile, lighting!.effects).join(', ')})` : hatch;
  const accent = scene.Accent === '' ? 'cover' : scene.Accent === followsLighting ? 'lighting' : 'custom';
  const text = scene.TextColor === '' ? 'default' : scene.TextColor === followsLighting ? 'lighting' : 'custom';
  const linked = accent === 'lighting' || text === 'lighting' || scene.VisualizerColor === followsLighting;
  const glitchColours = profile && profile.All.Effect === 1000 ? profile.All.Colors : ['#00D7FF', '#FF00AA', '#FFFFFF'];

  return (
    <div className="grid gap-6">
      <section className="grid gap-3">
        <SectionHeading description="The look of the cards, and a moving backdrop behind the modules." title="Screen style" />
        <OptionGrid min="10rem">
          {screenStyles.map((style) => (
            <OptionTile
              key={style.value}
              label={
                <span className="sync-label">
                  {style.label}
                  <span>{style.hint}</span>
                </span>
              }
              onSelect={() => edit({ Style: style.value })}
              selected={scene.Style === style.value}
            >
              <span className="style-swatch" data-style={style.value}>
                <span className="stage-style" data-style={style.value} />
                <span className="stage-card" />
              </span>
            </OptionTile>
          ))}
        </OptionGrid>
        <div className="panel-rows">
          <Toggle checked={scene.GlassCards} description="Puts the clock and weather on cards like the other modules." label="Glass cards" onChange={(GlassCards) => edit({ GlassCards })} />
        </div>
      </section>

      <section className="grid gap-3">
        <SectionHeading action={linked && <LinkedBadge />} description="The highlighted lyric line, the visualizer and the song line use it." title="Accent colour" />
        <OptionGrid min="10rem">
          <OptionTile label="Album cover" onSelect={() => edit({ Accent: '' })} selected={accent === 'cover'}>
            <span className="sync-chip">
              <Icon name="disc" size={16} />
            </span>
          </OptionTile>
          <OptionTile label={link.name && link.colour ? `Active lighting · ${link.name}` : 'Active lighting'} onSelect={() => edit({ Accent: followsLighting })} selected={accent === 'lighting'}>
            <span className="sync-chip" style={chip(lightingChip)} />
          </OptionTile>
          <OptionTile label="Custom" onSelect={() => accent !== 'custom' && edit({ Accent: displayColours[1]! })} selected={accent === 'custom'}>
            <span className="sync-chip" style={chip(accent === 'custom' ? scene.Accent : displayColours[1]!)} />
          </OptionTile>
        </OptionGrid>
        <div className="panel-rows">
          {accent === 'custom' && (
            <Row label="Accent colour">
              <ColorSwatches colors={displayColours} label="Accent colour" onChange={(Accent) => edit({ Accent })} value={scene.Accent} />
            </Row>
          )}
          <Row hint="The clock, titles and numbers in this scene." label="Text colour">
            <SegmentedControl
              label="Text colour"
              onChange={(next) => edit({ TextColor: next === 'default' ? '' : next === 'lighting' ? followsLighting : displayColours[0]! })}
              options={[
                { value: 'default', label: 'Default' },
                { value: 'lighting', label: 'Active lighting' },
                { value: 'custom', label: 'Custom' },
              ]}
              value={text}
            />
          </Row>
          {text === 'custom' && (
            <Row label="Custom text colour">
              <ColorSwatches colors={displayColours} label="Text colour" onChange={(TextColor) => edit({ TextColor })} value={scene.TextColor} />
            </Row>
          )}
          {linked && <Note>{link.colour ? 'Colours follow the active lighting profile and change with it. Text gets a soft tint so it stays easy to read.' : `${link.problem}, so the accent uses the album cover and text stays white until a profile with a colour is active. Rainbow-style effects have no colour of their own.`}</Note>}
        </div>
      </section>

      <section className="grid gap-3">
        <SectionHeading description="Echo the case lighting on this screen." title="Lighting effects" />
        <div className="panel-rows">
          <Toggle checked={scene.MirrorLighting} description="A subtle layer that follows Glitch and music-synced lighting while they run." label="Mirror lighting effects" onChange={(MirrorLighting) => edit({ MirrorLighting })} />
          {scene.MirrorLighting && (
            <>
              <div className="panel-row">
                <OptionGrid min="13rem">
                  <OptionTile
                    label={
                      <span className="sync-label">
                        Glitch
                        <span>Brief tears and flashes, in step with the lights.</span>
                      </span>
                    }
                    onSelect={() => edit({ MirrorGlitch: !scene.MirrorGlitch })}
                    selected={scene.MirrorGlitch}
                  >
                    <EffectStrip colours={glitchColours} effect={1000} />
                  </OptionTile>
                  <OptionTile
                    label={
                      <span className="sync-label">
                        Music sync
                        <span>A soft glow that pulses with the beat.</span>
                      </span>
                    }
                    onSelect={() => edit({ MirrorMusic: !scene.MirrorMusic })}
                    selected={scene.MirrorMusic}
                  >
                    <SyncStrip colour={link.colour ?? '#E8B84B'} mode="Pulse" />
                  </OptionTile>
                </OptionGrid>
              </div>
              <Row hint="Low keeps the lyrics crisp." label="Intensity">
                <Range format={percent} label="Intensity" max={1} min={0.1} onChange={(MirrorIntensity) => edit({ MirrorIntensity })} step={0.05} value={scene.MirrorIntensity} />
              </Row>
              <Row hint={scene.MirrorLayer === 'Over' ? 'Drawn over the modules, but never over the lyrics.' : 'Under the dimming and the modules, so it stays soft.'} label="Layer">
                <SegmentedControl
                  label="Layer"
                  onChange={(MirrorLayer) => edit({ MirrorLayer })}
                  options={[
                    { value: 'Behind', label: 'Behind modules' },
                    { value: 'Over', label: 'Over the scene' },
                  ]}
                  value={scene.MirrorLayer}
                />
              </Row>
            </>
          )}
        </div>
      </section>
    </div>
  );
}

export function SceneEditor({ scene, onOpen, onClose }: { scene: Scene; onOpen: (id: string) => void; onClose: () => void }) {
  const { settings, update, setSettings, app } = useStore();
  const [tab, setTab] = useState<EditorTab>('modules');
  const [deleting, setDeleting] = useState(false);
  const [replacing, setReplacing] = useState<LayoutInfo | null>(null);
  const [snap, setSnap] = useState(true);
  const [showGrid, setShowGrid] = useState(false);
  const design = designSize(app.lyricsScreen);
  const placements = placementsOf(scene, app.layouts, design);
  const [picked, setPicked] = useState('');
  const index = placements.findIndex((item) => item.Widget === picked);
  const selected = placements[index];
  const labelOf = (widget: string) => app.widgets.find((candidate) => candidate.id === widget)?.label ?? widget;
  const edit = (patch: Partial<Scene>) => update({ Scenes: settings.Scenes.map((candidate) => (candidate.Id === scene.Id ? { ...candidate, ...patch } : candidate)) });
  const place = (next: WidgetPlacement[]) => edit(customPatch(scene, app.layouts, next));
  const remove = (widget: string) => {
    place(placements.filter((item) => item.Widget !== widget));
    if (picked === widget) setPicked('');
  };
  const showing = settings.SceneOverride === scene.Id;

  const duplicate = () => {
    const created: Scene = { ...structuredClone(scene), Id: `s${Date.now()}`, Name: `${scene.Name} copy` };
    update({ Scenes: [...settings.Scenes, created] });
    onOpen(created.Id);
  };

  const removeScene = () => {
    update(withoutScene(settings, scene.Id));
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
        <SceneCanvas onChange={place} onRemove={remove} onSelect={setPicked} scene={scene} selected={selected?.Widget ?? ''} showGrid={showGrid} snap={snap} />
        <div className="flex flex-wrap items-center gap-x-5 gap-y-2 text-micro text-muted">
          <span className="mono-sm">
            {design.width} × {design.height}
          </span>
          <span className="flex items-center gap-2">
            Snap
            <Switch checked={snap} label="Snap to edges and the grid" onChange={setSnap} />
          </span>
          <span className="flex items-center gap-2">
            Grid
            <Switch checked={showGrid} label="Show the grid" onChange={setShowGrid} />
          </span>
          <span className="ml-auto flex flex-wrap items-center gap-1.5">
            <Kbd>Alt</Kbd> free · <Kbd>↑↓←→</Kbd> nudge · <Kbd>Shift</Kbd> 10 px · <Kbd>Del</Kbd> remove · <Kbd>Esc</Kbd> cancel
          </span>
        </div>
      </div>

      <Tabs id="scene" label="Scene settings" onChange={setTab} tabs={tabs} value={tab} />

      <TabPanel id="scene" value={tab}>
        {tab === 'modules' && (
          <div className="grid items-start gap-5" style={{ gridTemplateColumns: 'minmax(0,1fr) minmax(0,23rem)' }}>
            <div className="grid gap-5">
              <div className="grid gap-2.5">
                <SectionHeading description="Top of the list is in front. Drag to change the order." title="In this scene" />
                {placements.length === 0 ? (
                  <p className="text-small text-muted">Nothing yet. Add a module below.</p>
                ) : (
                  <SortableList
                    getKey={(item) => item.Widget}
                    items={[...placements].reverse()}
                    label="Modules in this scene"
                    onReorder={(next) => place([...next].reverse())}
                    renderItem={(item, { grip }) => (
                      <div className={`flex items-center gap-1.5 rounded-field border py-1 pr-1 pl-1 ${item.Widget === picked ? 'border-accent bg-raised' : 'border-line-soft bg-surface'}`}>
                        {grip}
                        <button aria-pressed={item.Widget === picked} className="flex min-w-0 flex-1 items-center gap-2.5 bg-transparent p-0 text-left" onClick={() => setPicked(item.Widget)} type="button">
                          <span className={`grid size-7 shrink-0 place-items-center rounded-field bg-raised ${item.Widget === picked ? 'text-accent' : 'text-muted'}`}>
                            <Icon name={widgetIcons[item.Widget] ?? 'square'} size={15} />
                          </span>
                          <span className="truncate text-small">{labelOf(item.Widget)}</span>
                        </button>
                        <IconButton icon="trash" label={`Remove ${labelOf(item.Widget)}`} onClick={() => remove(item.Widget)} size="small" />
                      </div>
                    )}
                  />
                )}
              </div>
              {placements.length < app.widgets.length && (
                <div className="grid gap-2.5">
                  <SectionHeading title="Add a module" />
                  <OptionGrid min="8.5rem">
                    {app.widgets
                      .filter((widget) => !placements.some((item) => item.Widget === widget.id))
                      .map((widget) => (
                        <OptionTile
                          key={widget.id}
                          label={
                            <span className="flex items-center justify-between gap-2">
                              {widget.label}
                              <Icon className="text-faint" name="plus" size={14} />
                            </span>
                          }
                          onSelect={() => {
                            place([...placements, newPlacement(widget.id)]);
                            setPicked(widget.id);
                          }}
                          selected={false}
                        >
                          <span className="grid size-8 place-items-center rounded-field bg-raised text-muted">
                            <Icon name={widgetIcons[widget.id] ?? 'square'} size={16} />
                          </span>
                        </OptionTile>
                      ))}
                  </OptionGrid>
                </div>
              )}
              <Disclosure description={scene.Layout === 'Custom' ? 'Ready-made layouts. Picking one replaces your custom layout.' : 'Ready-made layouts to start from.'} title="Starting points">
                <div className="grid gap-3 p-4">
                  {scene.Layout === 'Custom' && (
                    <span>
                      <Badge tone="accent">Custom layout</Badge>
                    </span>
                  )}
                  <OptionGrid min="11rem">
                    {app.layouts.map((preset) => (
                      <OptionTile key={preset.id} label={preset.name} onSelect={() => (scene.Layout === 'Custom' ? setReplacing(preset) : edit(presetPatch(preset)))} selected={scene.Layout === preset.id}>
                        <SceneThumb scene={{ ...scene, ...presetPatch(preset) }} />
                      </OptionTile>
                    ))}
                  </OptionGrid>
                </div>
              </Disclosure>
            </div>
            <div className="panel p-4">
              {selected ? (
                <ModuleInspector
                  item={selected}
                  onOptions={(patch) => edit({ Options: { ...scene.Options, ...patch } })}
                  onPlacement={(patch) => place(placements.map((item, position) => (position === index ? { ...item, ...patch } : item)))}
                  onRemove={() => remove(selected.Widget)}
                  onScene={edit}
                  scene={scene}
                />
              ) : placements.length === 0 ? (
                <EmptyState icon="plus" title="No modules yet">
                  Add one from the list. This scene shows only the background until you do.
                </EmptyState>
              ) : (
                <p className="py-8 text-center text-small text-muted">Select a module on the screen or in the list to adjust it.</p>
              )}
            </div>
          </div>
        )}

        {tab === 'background' && (
          <div className="grid gap-5">
            <div className="panel-rows">
              <Toggle checked={scene.UseSharedBackground} description="Every scene uses the background from the Case screen page unless it has its own." label="Use the shared background" onChange={(shared) => useOwnBackground(!shared)} />
              {!scene.UseSharedBackground && (
                <div className="panel-row">
                  <BackgroundEditor onChange={(patch: Partial<Backdrop>) => edit(patch)} value={scene} />
                </div>
              )}
            </div>
            <div className="panel-rows">
              <Row hint="Darkens the background so the modules stay readable." label="Dimming">
                <Range format={percent} label="Dimming" max={1.5} min={0} onChange={(Dim) => edit({ Dim })} step={0.05} value={scene.Dim} />
              </Row>
              <Row hint="How the dimming is spread over the screen." label="Dimming shape">
                <SegmentedControl
                  label="Dimming shape"
                  onChange={(Scrim) => edit({ ...customPatch(scene, app.layouts, placements), Scrim })}
                  options={[{ value: 'Gradient', label: 'Gradient' }, { value: 'Flat', label: 'Even' }, { value: 'None', label: 'None' }]}
                  value={scrimOf(scene, app.layouts)}
                />
              </Row>
            </div>
          </div>
        )}

        {tab === 'style' && <LookTab edit={edit} scene={scene} />}

        {tab === 'visualizer' && <VisualizerTab edit={edit} scene={scene} />}
      </TabPanel>

      {replacing && (
        <ConfirmDialog confirmLabel="Replace the layout" onClose={() => setReplacing(null)} onConfirm={() => edit(presetPatch(replacing))} title={`Start from ${replacing.name}?`}>
          <p>Your custom positions and sizes in this scene are replaced. Colours, background and module options stay.</p>
        </ConfirmDialog>
      )}

      {deleting && (
        <ConfirmDialog confirmLabel="Delete scene" onClose={() => setDeleting(false)} onConfirm={async () => removeScene()} title={`Delete ${scene.Name}?`} tone="danger">
          <p>Anything that used this scene switches to another one.</p>
        </ConfirmDialog>
      )}
    </div>
  );
}
