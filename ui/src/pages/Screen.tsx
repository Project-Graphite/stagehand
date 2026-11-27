import { PageHeader, SegmentedControl, Select } from '@project-graphite/ui';
import { LivePreview } from '../components/LivePreview.tsx';
import { SceneEditor } from '../components/SceneEditor.tsx';
import { Row, Section } from '../components/Section.tsx';
import { useStore } from '../store.tsx';

export function Screen() {
  const { settings, update, app } = useStore();
  const scenes = settings.Scenes.map((scene) => ({ value: scene.Id, label: scene.Name }));

  return (
    <div className="grid gap-8">
      <PageHeader title="Screen" />
      <LivePreview />

      <Section title="Which scene shows when" description="Stagehand switches scenes by itself. Pick one for each situation. Rules on the Automations page can take over, for example while a game runs.">
        <Row label="While music plays">
          <Select size="small" aria-label="Scene while music plays" onChange={(SceneMusic) => update({ SceneMusic })} options={scenes} value={settings.SceneMusic} />
        </Row>
        <Row label="When nothing plays">
          <Select size="small" aria-label="Scene when nothing plays" onChange={(SceneIdle) => update({ SceneIdle })} options={scenes} value={settings.SceneIdle} />
        </Row>
        <Row hint="How long the music has to stay paused first." label="Switch after">
          <SegmentedControl label="Switch after" onChange={(value) => update({ IdleAfterPauseSeconds: Number(value) })} options={[{ value: '5', label: '5 s' }, { value: '20', label: '20 s' }, { value: '60', label: '1 min' }]} value={String(settings.IdleAfterPauseSeconds)} />
        </Row>
      </Section>

      <SceneEditor />

      <Section title="Lyrics" description="How the lyrics widget looks, in every scene.">
        <Row label="Font">
          <Select size="small"
            aria-label="Font"
            onChange={(LyricFont) => update({ LyricFont })}
            options={[{ value: '', label: 'Default' }, ...app.fonts.map((font) => ({ value: font, label: font }))]}
            searchable
            value={settings.LyricFont}
          />
        </Row>
        <Row label="Size">
          <SegmentedControl label="Size" onChange={(LyricSize) => update({ LyricSize })} options={(['S', 'M', 'L', 'XL'] as const).map((value) => ({ value, label: value }))} value={settings.LyricSize} />
        </Row>
        <Row label="Alignment">
          <SegmentedControl label="Alignment" onChange={(LyricAlign) => update({ LyricAlign })} options={[{ value: 'Left', label: 'Left' }, { value: 'Center', label: 'Centre' }]} value={settings.LyricAlign} />
        </Row>
        <Row label="Highlight">
          <SegmentedControl label="Highlight" onChange={(Highlight) => update({ Highlight })} options={[{ value: 'Lines', label: 'Line by line' }, { value: 'Words', label: 'Word by word' }]} value={settings.Highlight} />
        </Row>
        <Row label="Highlight colour">
          <SegmentedControl label="Highlight colour" onChange={(HighlightColor) => update({ HighlightColor })} options={[{ value: 'White', label: 'White' }, { value: 'Cover', label: 'From cover' }]} value={settings.HighlightColor} />
        </Row>
        <Row hint="For Japanese and Korean songs." label="Romanized lyrics">
          <SegmentedControl label="Romanized lyrics" onChange={(RomanizeMode) => update({ RomanizeMode })} options={[{ value: 'Off', label: 'Off' }, { value: 'Below', label: 'Below' }, { value: 'Only', label: 'Only' }]} value={settings.RomanizeMode} />
        </Row>
      </Section>
    </div>
  );
}
