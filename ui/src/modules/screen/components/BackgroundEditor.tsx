import type { Backdrop, SceneBackground } from '../../../shared/bridge/bridge.ts';
import { designSize } from '../../../shared/utils/scenes.ts';
import { useStore } from '../../../shared/store/store.tsx';
import { BackdropPreview } from '../../../shared/components/BackdropPreview.tsx';
import { BackgroundFramer } from './BackgroundFramer.tsx';
import { percent, pixels, SliderField } from './Field.tsx';
import { OptionGrid, OptionTile } from '../../../shared/components/ui/index.ts';
import { WallpaperPicker } from './WallpaperPicker.tsx';

const types: { value: SceneBackground; label: string }[] = [
  { value: 'Cover', label: 'Album cover' },
  { value: 'Media', label: 'Image or video' },
  { value: 'Wallpaper', label: 'Wallpaper Engine' },
  { value: 'Plain', label: 'Plain' },
];

const standIn = { Blur: 0, Brightness: 1, Saturation: 1 };

export function BackgroundEditor({ value, onChange }: { value: Backdrop; onChange: (patch: Partial<Backdrop>) => void }) {
  const { app } = useStore();
  const design = designSize(app.lyricsScreen);
  const frame = { aspectRatio: `${design.width} / ${design.height}`, containerType: 'inline-size' } as const;

  return (
    <div className="grid gap-4">
      <OptionGrid min="9.5rem">
        {types.map((type) => (
          <OptionTile key={type.value} label={type.label} onSelect={() => onChange({ Background: type.value })} selected={value.Background === type.value}>
            <div className="relative overflow-hidden rounded-field border border-line-soft" style={frame}>
              <BackdropPreview designWidth={design.width} look={{ ...value, ...standIn, Background: type.value }} />
            </div>
          </OptionTile>
        ))}
      </OptionGrid>

      {value.Background === 'Media' && <BackgroundFramer onChange={onChange} value={value} />}
      {value.Background === 'Wallpaper' && (
        <div className="grid gap-3">
          <WallpaperPicker onChange={(WallpaperFile) => onChange({ WallpaperFile })} value={value.WallpaperFile} />
          <p className="text-small text-muted">Stagehand sets the wallpaper on the case screen only, and puts back what was there before when the scene changes. Wallpaper Engine has to be running.</p>
        </div>
      )}
      {value.Background === 'Cover' && <p className="text-small text-muted">Soft moving colours taken from the cover of the song that is playing.</p>}
      {value.Background === 'Plain' && <p className="text-small text-muted">A calm dark gradient.</p>}

      {value.Background !== 'Plain' && (
        <div className="grid gap-1 border-t border-line-soft pt-3">
          {value.Background !== 'Wallpaper' && <SliderField format={pixels} label="Blur" max={40} min={0} onChange={(Blur) => onChange({ Blur })} step={1} value={value.Blur} />}
          <SliderField format={percent} label="Brightness" max={1.5} min={0.4} onChange={(Brightness) => onChange({ Brightness })} step={0.05} value={value.Brightness} />
          {value.Background === 'Cover' && <SliderField format={percent} label="Colour strength" max={2} min={0} onChange={(Saturation) => onChange({ Saturation })} step={0.05} value={value.Saturation} />}
        </div>
      )}
    </div>
  );
}
