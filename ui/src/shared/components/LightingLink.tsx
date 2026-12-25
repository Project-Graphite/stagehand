import { activeLighting } from '../utils/lighting.ts';
import { useLive, useStore } from '../store/store.tsx';
import { Badge, Button, Row } from './ui/index.ts';

export function useActiveLighting() {
  const { lighting, caseState } = useLive();
  return activeLighting(lighting, caseState.lightsOff);
}

export function LinkedBadge({ compact = false }: { compact?: boolean }) {
  const link = useActiveLighting();
  if (!link.colour) return <Badge tone="wip">{link.problem}</Badge>;
  return (
    <Badge tone="accent">
      <span className="size-2 shrink-0 rounded-full" style={{ background: link.colour }} />
      {compact ? 'Active lighting' : `Linked · ${link.name}`}
    </Badge>
  );
}

export function MirrorStatus({ effect }: { effect: 'glitch' | 'music' }) {
  const { settings } = useStore();
  const count = settings.Scenes.filter((scene) => scene.MirrorLighting && (effect === 'glitch' ? scene.MirrorGlitch : scene.MirrorMusic)).length;
  return (
    <Row hint={count > 0 ? `Mirrored on ${count} case screen ${count === 1 ? 'scene' : 'scenes'}.` : 'Not mirrored on the case screen.'} label="On the case screen">
      <Button onClick={() => (location.hash = '#/screen')} size="small" variant="text">
        Configure on Case screen
      </Button>
    </Row>
  );
}