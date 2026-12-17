import { BackgroundEditor } from '../components/BackgroundEditor.tsx';
import { LivePreview } from '../../../shared/components/LivePreview.tsx';
import { LyricsLook } from '../components/LyricsLook.tsx';
import { SceneEditor } from '../components/SceneEditor.tsx';
import { SceneList, SituationCards, useGameRule } from '../components/SceneCards.tsx';
import { PageHeader, SectionHeading, TabPanel, Tabs } from '../../../shared/components/ui/index.ts';
import { useHashParams, useHashTab } from '../../../shared/utils/hash.ts';
import { useStore } from '../../../shared/store/store.tsx';

const close = () => {
  location.hash = '#/screen';
};

export function Screen() {
  const { settings, update } = useStore();
  const params = useHashParams();
  const [tab = 'scenes', setTab] = useHashTab(['scenes', 'background', 'lyrics'] as const);
  const game = useGameRule();
  const alias = { idle: settings.SceneIdle, music: settings.SceneMusic, game: game.sceneId }[params.get('edit') ?? ''] ?? params.get('edit');
  const editing = settings.Scenes.find((scene) => scene.Id === (params.get('scene') ?? alias));

  return (
    <div className="grid gap-6">
      <PageHeader title="Case screen">What the case screen shows, and how it looks.</PageHeader>
      {!editing && <LivePreview />}
      {editing ? (
        <SceneEditor key={editing.Id} onClose={close} onOpen={(id) => (location.hash = `#/screen?scene=${encodeURIComponent(id)}`)} scene={editing} />
      ) : (
        <>
          <Tabs
            id="screen"
            label="Case screen sections"
            onChange={setTab}
            tabs={[
              { value: 'scenes', label: 'Scenes' },
              { value: 'background', label: 'Background' },
              { value: 'lyrics', label: 'Lyrics look' },
            ]}
            value={tab}
          />
          <TabPanel id="screen" value={tab}>
            {tab === 'scenes' && (
              <>
                <SituationCards />
                <SceneList />
              </>
            )}
            {tab === 'background' && (
              <section className="grid gap-3">
                <SectionHeading description="Used by every scene, unless a scene has its own." title="Background" />
                <div className="panel p-4">
                  <BackgroundEditor onChange={(patch) => update({ Backdrop: { ...settings.Backdrop, ...patch } })} value={settings.Backdrop} />
                </div>
              </section>
            )}
            {tab === 'lyrics' && <LyricsLook />}
          </TabPanel>
        </>
      )}
    </div>
  );
}
