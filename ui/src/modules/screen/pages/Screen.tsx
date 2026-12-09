import { useEffect, useState } from 'react';
import { BackgroundEditor } from '../components/BackgroundEditor.tsx';
import { LivePreview } from '../../../shared/components/LivePreview.tsx';
import { LyricsLook } from '../components/LyricsLook.tsx';
import { SceneEditor } from '../components/SceneEditor.tsx';
import { SceneList, SituationCards, useGameRule } from '../components/SceneCards.tsx';
import { PageHeader, SectionHeading } from '../../../shared/components/ui/index.ts';
import { useStore } from '../../../shared/store/store.tsx';

function useHashParams() {
  const read = () => new URLSearchParams(location.hash.split('?')[1] ?? '');
  const [params, setParams] = useState(read);
  useEffect(() => {
    const follow = () => setParams(read());
    window.addEventListener('hashchange', follow);
    return () => window.removeEventListener('hashchange', follow);
  }, []);
  return params;
}

const close = () => {
  location.hash = '#/screen';
};

export function Screen() {
  const { settings, update } = useStore();
  const params = useHashParams();
  const game = useGameRule();
  const alias = { idle: settings.SceneIdle, music: settings.SceneMusic, game: game.sceneId }[params.get('edit') ?? ''] ?? params.get('edit');
  const editing = settings.Scenes.find((scene) => scene.Id === (params.get('scene') ?? alias));

  return (
    <div className="grid gap-6">
      <PageHeader title="Screen">What the case screen shows, and how it looks.</PageHeader>
      {!editing && <LivePreview />}
      {editing ? (
        <SceneEditor key={editing.Id} onClose={close} onOpen={(id) => (location.hash = `#/screen?scene=${encodeURIComponent(id)}`)} scene={editing} />
      ) : (
        <>
          <section className="grid gap-3">
            <SectionHeading description="Used by every scene, unless a scene has its own." title="Background" />
            <div className="panel p-4">
              <BackgroundEditor onChange={(patch) => update({ Backdrop: { ...settings.Backdrop, ...patch } })} value={settings.Backdrop} />
            </div>
          </section>
          <SituationCards />
          <SceneList />
          <LyricsLook />
        </>
      )}
    </div>
  );
}
