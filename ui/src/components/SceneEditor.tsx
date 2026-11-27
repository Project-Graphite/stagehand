import { Button, ConfirmDialog, SegmentedControl, Select, TextField } from '@project-graphite/ui';
import { useEffect, useState } from 'react';
import type { LayoutInfo, Scene, SceneBackground, VisualizerStyle } from '../bridge.ts';
import { useStore } from '../store.tsx';
import { BackgroundFramer } from './BackgroundFramer.tsx';
import { Row, Section } from './Section.tsx';
import { WallpaperPicker } from './WallpaperPicker.tsx';
import { WeatherSetup } from './WeatherSetup.tsx';

const backgrounds: { value: SceneBackground; label: string }[] = [
  { value: 'Cover', label: 'Album cover' },
  { value: 'Media', label: 'My image or video' },
  { value: 'Wallpaper', label: 'Wallpaper Engine' },
  { value: 'Plain', label: 'Plain' },
];
const dimChoices = [
  { value: '0', label: 'None' },
  { value: '0.5', label: 'Light' },
  { value: '1', label: 'Normal' },
  { value: '1.4', label: 'Strong' },
];
const visualizers: VisualizerStyle[] = ['Off', 'Bars', 'Mirror', 'Wave', 'Ribbon'];

function LayoutPreview({ layout }: { layout: LayoutInfo }) {
  const row = layout.slots.filter((slot) => !slot.line);
  return (
    <span aria-hidden="true" className="layout-preview">
      <span className="layout-row">
        {row.map((slot) => (
          <span className="layout-slot" key={slot.label} style={{ flex: slot.fixed ? `0 0 ${(slot.fixed < 0 ? 352 : slot.fixed) / 19.2}%` : slot.weight }} />
        ))}
      </span>
      {layout.slots.some((slot) => slot.line) && <span className="layout-line" />}
    </span>
  );
}

function NameField({ scene, onChange }: { scene: Scene; onChange: (name: string) => void }) {
  const [draft, setDraft] = useState(scene.Name);
  useEffect(() => setDraft(scene.Name), [scene.Id, scene.Name]);
  return <TextField label="Name" onBlur={() => draft.trim() && draft !== scene.Name && onChange(draft.trim())} onChange={(event) => setDraft(event.target.value)} value={draft} />;
}

export function SceneEditor() {
  const { settings, update, app } = useStore();
  const [selectedId, setSelectedId] = useState(settings.SceneMusic);
  const [deleting, setDeleting] = useState(false);
  const scene = settings.Scenes.find((candidate) => candidate.Id === selectedId) ?? settings.Scenes[0]!;
  const layout = app.layouts.find((candidate) => candidate.id === scene.Layout) ?? app.layouts[0]!;
  const widgets = layout.slots.map((_, index) => scene.Widgets[index] ?? '');
  const edit = (patch: Partial<Scene>) => update({ Scenes: settings.Scenes.map((candidate) => (candidate.Id === scene.Id ? { ...candidate, ...patch } : candidate)) });
  const defaults = (next: LayoutInfo) => next.slots.map((slot) => slot.default);

  const add = (source: Scene | null) => {
    const created: Scene = source
      ? { ...structuredClone(source), Id: `s${Date.now()}`, Name: `${source.Name} copy` }
      : { Id: `s${Date.now()}`, Name: 'New scene', Background: 'Plain', MediaPath: '', MediaZoom: 1, MediaFocusX: 0.5, MediaFocusY: 0.5, WallpaperFile: '', Layout: 'Lyrics', Widgets: defaults(app.layouts.find((candidate) => candidate.id === 'Lyrics') ?? layout), Visualizer: 'Off', Dim: 1 };
    update({ Scenes: [...settings.Scenes, created] });
    setSelectedId(created.Id);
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
    setSelectedId(first);
    setDeleting(false);
  };

  const setWidget = (slot: number, id: string) => edit({ Widgets: widgets.map((current, index) => (index === slot ? id : id && current === id ? '' : current)) });
  const dim = dimChoices.reduce((best, choice) => (Math.abs(Number(choice.value) - scene.Dim) < Math.abs(Number(best.value) - scene.Dim) ? choice : best));

  return (
    <>
      <Section title="Edit a scene" description="A scene is a background plus a layout with a widget in each slot.">
        <Row label="Scene">
          <Select size="small" aria-label="Scene" onChange={setSelectedId} options={settings.Scenes.map((candidate) => ({ value: candidate.Id, label: candidate.Name }))} value={scene.Id} />
          <Button size="small" variant="secondary" onClick={() => add(null)}>
            New
          </Button>
          <Button size="small" variant="secondary" onClick={() => add(scene)}>
            Duplicate
          </Button>
          <Button disabled={settings.Scenes.length < 2} size="small" variant="text" onClick={() => setDeleting(true)}>
            Delete
          </Button>
        </Row>
        <div className="panel-row">
          <NameField onChange={(Name) => edit({ Name })} scene={scene} />
        </div>
      </Section>

      <Section title="Background">
        <Row label="Background">
          <SegmentedControl<SceneBackground> label="Background" onChange={(Background) => edit({ Background })} options={backgrounds} value={scene.Background} />
        </Row>
        {scene.Background === 'Cover' && <p className="panel-row text-small text-muted">Soft moving colours taken from the cover of the song that is playing.</p>}
        {scene.Background === 'Media' && (
          <div className="panel-row">
            <BackgroundFramer onChange={edit} scene={scene} />
          </div>
        )}
        {scene.Background === 'Wallpaper' && (
          <div className="panel-row grid gap-3">
            <WallpaperPicker onChange={(WallpaperFile) => edit({ WallpaperFile })} value={scene.WallpaperFile} />
            <p className="text-small text-muted">
              Stagehand sets the wallpaper on the case screen only, and puts back what was there before when the scene changes. Wallpaper Engine has to be running.
            </p>
          </div>
        )}
        <Row hint="Darkens the background so the widgets stay readable." label="Dimming">
          <SegmentedControl label="Dimming" onChange={(value) => edit({ Dim: Number(value) })} options={dimChoices} value={dim.value} />
        </Row>
        <Row hint="Moves with the music, behind the widgets." label="Visualizer">
          <SegmentedControl<VisualizerStyle> label="Visualizer" onChange={(Visualizer) => edit({ Visualizer })} options={visualizers.map((value) => ({ value, label: value }))} value={scene.Visualizer} />
        </Row>
      </Section>

      <Section title="Layout">
        <div className="panel-row grid grid-cols-2 gap-3 sm:grid-cols-4">
          {app.layouts.map((candidate) => (
            <button aria-pressed={candidate.id === scene.Layout} className="layout-card" key={candidate.id} onClick={() => edit({ Layout: candidate.id, Widgets: defaults(candidate) })} type="button">
              <LayoutPreview layout={candidate} />
              <span className="text-small text-ink">{candidate.name}</span>
            </button>
          ))}
        </div>
        {layout.slots.map((slot, index) => (
          <Row key={slot.label} label={slot.label}>
            <Select size="small"
              aria-label={slot.label}
              onChange={(id) => setWidget(index, id)}
              options={[{ value: '', label: 'Nothing' }, ...app.widgets.filter((widget) => (widget.id === 'songline') === slot.line).map((widget) => ({ value: widget.id, label: widget.label }))]}
              value={widgets[index]!}
            />
          </Row>
        ))}
        {layout.slots.length === 0 && <p className="panel-row text-small text-muted">This layout shows only the background.</p>}
        <p className="panel-row text-small text-muted">Calendar is not available: it needs an account sign-in. The left and right slots hide on a narrow screen.</p>
      </Section>

      {widgets.includes('weather') && (
        <Section title="Weather">
          <div className="panel-row">
            <WeatherSetup />
          </div>
        </Section>
      )}

      {deleting && (
        <ConfirmDialog confirmLabel="Delete scene" onClose={() => setDeleting(false)} onConfirm={async () => remove()} title={`Delete ${scene.Name}?`}>
          <p>Anything that used this scene switches to another one.</p>
        </ConfirmDialog>
      )}
    </>
  );
}
