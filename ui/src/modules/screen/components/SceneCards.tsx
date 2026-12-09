import { useEffect, useState } from 'react';
import { host, type AutomationRule, type Scene } from '../../../shared/bridge/bridge.ts';
import { fav } from '../../../shared/utils/favourites.ts';
import { followsLighting } from '../../../shared/utils/lighting.ts';
import { blankScene, withoutScene } from '../../../shared/utils/scenes.ts';
import { useStore } from '../../../shared/store/store.tsx';
import { Range } from '../../../shared/components/Controls.tsx';
import { LinkedBadge } from '../../../shared/components/LightingLink.tsx';
import { SceneThumb } from '../../../shared/components/SceneCanvas.tsx';
import { Badge, Button, ConfirmDialog, Icon, Menu, OptionGrid, Row, Section, SectionHeading, SegmentedControl, Select } from '../../../shared/components/ui/index.ts';

const openScene = (id: string) => {
  location.hash = `#/screen?scene=${encodeURIComponent(id)}`;
};

export function useGameRule() {
  const [rules, setRules] = useState<AutomationRule[] | null>(null);
  useEffect(() => {
    host.call('rules.get').then(setRules);
  }, []);
  const rule = rules?.find((candidate) => candidate.Triggers.some((trigger) => trigger.Type === 'game') && candidate.Actions.some((action) => action.Type === 'scene')) ?? null;
  const sceneId = rule?.Actions.find((action) => action.Type === 'scene')?.Value ?? '';
  const setScene = async (id: string) => {
    if (rule) setRules(await host.call('rules.save', { rule: { ...rule, Actions: rule.Actions.map((action) => (action.Type === 'scene' ? { ...action, Value: id } : action)) } }));
  };
  return { loaded: rules !== null, rule, sceneId, setScene };
}

function SituationCard({ title, hint, favourite, scene, scenes, onPick, disabled, note }: { title: string; favourite?: string; hint: string; scene: Scene | undefined; scenes: Scene[]; onPick: (id: string) => void; disabled?: boolean; note?: string }) {
  return (
    <div className="panel grid content-start gap-3 p-3" data-fav={favourite}>
      <div>
        <h3 className="text-h3">{title}</h3>
        <p className="text-small text-muted">{hint}</p>
      </div>
      {scene ? (
        <button aria-label={`Edit ${scene.Name}`} className="block rounded-field bg-transparent p-0 text-left transition-opacity hover:opacity-85" onClick={() => openScene(scene.Id)} type="button">
          <SceneThumb scene={scene} />
        </button>
      ) : (
        <div className="grid aspect-[1920/464] place-items-center rounded-panel border border-dashed border-line text-small text-muted">No scene</div>
      )}
      <div className="flex items-center gap-2">
        <div className="min-w-0 flex-1">
          <Select aria-label={`Scene ${title.toLowerCase()}`} disabled={disabled} onChange={onPick} options={scenes.map((candidate) => ({ value: candidate.Id, label: candidate.Name }))} size="small" value={scene?.Id ?? ''} />
        </div>
        <Button disabled={!scene} icon="edit" onClick={() => scene && openScene(scene.Id)} size="small" variant="secondary">
          Edit
        </Button>
      </div>
      {note && <p className="text-micro text-muted">{note}</p>}
    </div>
  );
}

export function SituationCards() {
  const { settings, update } = useStore();
  const game = useGameRule();
  const find = (id: string) => settings.Scenes.find((scene) => scene.Id === id);

  return (
    <section className="grid gap-3">
      <SectionHeading description="Stagehand switches scenes by itself. Pick one for each situation. Rules on the Automations page can take over." title="Scenes" />
      <div className="grid gap-3" style={{ gridTemplateColumns: 'repeat(3, minmax(0, 1fr))' }}>
        <SituationCard favourite={fav.setting('SceneMusic')} hint="Lyrics and song details." onPick={(SceneMusic) => update({ SceneMusic })} scene={find(settings.SceneMusic)} scenes={settings.Scenes} title="While music plays" />
        <SituationCard favourite={fav.setting('SceneIdle')} hint="After the music has stopped for a while." onPick={(SceneIdle) => update({ SceneIdle })} scene={find(settings.SceneIdle)} scenes={settings.Scenes} title="When nothing plays" />
        <SituationCard
          disabled={!game.rule}
          hint="While a game is running."
          note={game.loaded && !game.rule ? 'No gaming rule. Add one under Automations.' : game.rule && !game.rule.Enabled ? 'The gaming rule is switched off in Automations.' : undefined}
          onPick={game.setScene}
          scene={find(game.sceneId)}
          scenes={settings.Scenes}
          title="While gaming"
        />
      </div>
      <Section>
        <Row favourite={fav.setting('IdleAfterPauseSeconds')} hint="How long the music has to stay paused first." label="Switch to the idle scene after">
          <SegmentedControl label="Switch after" onChange={(value) => update({ IdleAfterPauseSeconds: Number(value) })} options={[{ value: '5', label: '5 s' }, { value: '20', label: '20 s' }, { value: '60', label: '1 min' }]} value={String(settings.IdleAfterPauseSeconds)} />
        </Row>
        <Row favourite={fav.setting('TransitionSeconds')} hint="How long scenes take to fade into each other." label="Transition">
          <Range format={(value) => `${value.toFixed(2)} s`} label="Transition time" max={2} min={0.2} onChange={(TransitionSeconds) => update({ TransitionSeconds })} step={0.05} value={settings.TransitionSeconds} />
        </Row>
      </Section>
    </section>
  );
}

export function SceneList() {
  const { settings, update, app } = useStore();
  const game = useGameRule();
  const [deleting, setDeleting] = useState<Scene | null>(null);
  const roles = (id: string) => [id === settings.SceneMusic && 'Music', id === settings.SceneIdle && 'Idle', id === game.sceneId && 'Gaming'].filter(Boolean) as string[];

  const create = (source: Scene | null) => {
    const created: Scene = source
      ? { ...structuredClone(source), Id: `s${Date.now()}`, Name: `${source.Name} copy` }
      : blankScene({ Id: `s${Date.now()}`, Name: 'New scene', Widgets: app.layouts.find((candidate) => candidate.id === 'Lyrics')!.slots.map((slot) => slot.default) });
    update({ Scenes: [...settings.Scenes, created] });
    openScene(created.Id);
  };

  return (
    <section className="grid gap-3">
      <SectionHeading description="Every scene is a layout of modules over a background. Open one to change it." title="All scenes" />
      <OptionGrid min="15rem">
        {settings.Scenes.map((scene) => (
          <div className="panel grid gap-2 p-2" data-fav={fav.scene(scene.Id)} key={scene.Id}>
            <button aria-label={`Edit ${scene.Name}`} className="block rounded-field bg-transparent p-0 text-left transition-opacity hover:opacity-85" onClick={() => openScene(scene.Id)} type="button">
              <SceneThumb scene={scene} />
            </button>
            <div className="flex items-center gap-2 px-1">
              <div className="min-w-0 flex-1">
                <p className="truncate text-body">{scene.Name}</p>
                <div className="flex flex-wrap gap-1 pt-0.5">
                  {roles(scene.Id).map((role) => (
                    <Badge key={role} tone="accent">
                      {role}
                    </Badge>
                  ))}
                  {!scene.UseSharedBackground && <Badge>Own background</Badge>}
                  {[scene.Accent, scene.TextColor, scene.VisualizerColor].includes(followsLighting) && <LinkedBadge compact />}
                </div>
              </div>
              <Menu
                items={[
                  { label: 'Edit', icon: 'edit', onSelect: () => openScene(scene.Id) },
                  { label: 'Duplicate', icon: 'copy', onSelect: () => create(scene) },
                  { label: 'Delete', icon: 'trash', tone: 'danger', separated: true, disabled: settings.Scenes.length < 2, onSelect: () => setDeleting(scene) },
                ]}
                label={`${scene.Name} actions`}
                size="small"
              />
            </div>
          </div>
        ))}
        <button className="grid min-h-40 place-content-center justify-items-center gap-2 rounded-panel border border-dashed border-line bg-transparent text-muted transition-colors hover:border-muted hover:bg-raised hover:text-ink" onClick={() => create(null)} type="button">
          <Icon name="plus" size={22} />
          <span className="text-small">New scene</span>
        </button>
      </OptionGrid>
      {deleting && (
        <ConfirmDialog confirmLabel="Delete scene" onClose={() => setDeleting(null)} onConfirm={() => update(withoutScene(settings, deleting.Id))} title={`Delete ${deleting.Name}?`} tone="danger">
          <p>Anything that used this scene switches to another one.</p>
        </ConfirmDialog>
      )}
    </section>
  );
}
