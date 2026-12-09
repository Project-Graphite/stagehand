import type { Settings } from '../../../shared/bridge/bridge.ts';
import { fav } from '../../../shared/utils/favourites.ts';
import { followsLighting, lighten } from '../../../shared/utils/lighting.ts';
import { designSize } from '../../../shared/utils/scenes.ts';
import { useStore } from '../../../shared/store/store.tsx';
import { BackdropPreview, scrimBackground } from '../../../shared/components/BackdropPreview.tsx';
import { ChoiceField, ColourField, percent, SliderField, times } from './Field.tsx';
import { LinkedBadge, useActiveLighting } from '../../../shared/components/LightingLink.tsx';
import { Disclosure, SectionHeading, Select } from '../../../shared/components/ui/index.ts';

const sample = ['Midnight on the avenue', 'Lights are fading into blue', 'I can hear you calling out', 'Carry me to somewhere new', 'Hold the night a little while', 'Every road leads back to you', 'Echoes in the afterglow'];
const opacities = [1, 0.72, 0.5, 0.36, 0.24];
const blurs = [0, 0.6, 1.8, 3, 4.5];
const sizes = { S: 0.8, M: 1, L: 1.2, XL: 1.4 };

function Sample({ settings }: { settings: Settings }) {
  const { app } = useStore();
  const design = designSize(app.lyricsScreen);
  const link = useActiveLighting();
  const scale = sizes[settings.LyricSize];
  const accent = settings.HighlightColor === 'Cover' ? '#f7c23b' : settings.HighlightColor === followsLighting ? (link.colour ? lighten(link.colour, 0.45) : '#f7c23b') : '#ececef';
  const active = settings.LyricActiveColor || accent;
  const inactive = settings.LyricInactiveColor || 'rgb(236 236 239 / 0.55)';
  const unit = (value: number) => `${(value / design.width) * 100}cqw`;

  return (
    <div className="relative overflow-hidden rounded-panel border border-line bg-paper" style={{ aspectRatio: `${design.width} / ${design.height}`, containerType: 'inline-size' }}>
      <BackdropPreview designWidth={design.width} look={settings.Backdrop} />
      <div className="absolute inset-0" style={{ background: scrimBackground('Gradient', 1) }} />
      <div className="absolute inset-y-0 grid content-center overflow-hidden" style={{ left: unit(72), right: unit(72), textAlign: settings.LyricAlign === 'Center' ? 'center' : 'left', fontFamily: settings.LyricFont || undefined, maskImage: 'linear-gradient(transparent 0%, black 18%, black 82%, transparent 100%)' }}>
        {sample.map((text, index) => {
          const distance = Math.abs(index - 3);
          const isCurrent = distance === 0;
          if (distance > settings.LyricVisibleLines || distance > 4) return null;
          return (
            <p
              className="font-bold"
              key={text}
              style={{
                color: isCurrent ? active : inactive,
                opacity: opacities[Math.min(distance, 4)],
                filter: blurs[Math.min(distance, 4)]! > 0 ? `blur(${unit(blurs[Math.min(distance, 4)]! * 1.5)})` : undefined,
                fontSize: unit(50 * scale * 0.9),
                lineHeight: 1.25,
                marginBottom: unit(24 * scale * settings.LyricLineSpacing * 0.9),
                textShadow: isCurrent ? `0 0 ${unit(14 + 24 * settings.LyricGlow)} ${settings.LyricGlow > 0 ? active : 'rgb(255 255 255 / 0.25)'}` : undefined,
              }}
            >
              {text}
            </p>
          );
        })}
      </div>
    </div>
  );
}

export function LyricsLook() {
  const { settings, update, app } = useStore();

  return (
    <section className="grid gap-3">
      <SectionHeading description="How the lyrics look, in every scene. The preview is an approximation." title="Lyrics look" />
      <div className="panel grid gap-4 p-4">
        <Sample settings={settings} />
        <div className="grid gap-x-10 gap-y-4" style={{ gridTemplateColumns: 'repeat(2, minmax(0, 1fr))' }}>
          <div className="grid content-start gap-0.5">
            <ChoiceField favourite={fav.setting('LyricSize')} label="Size" onChange={(LyricSize) => update({ LyricSize })} options={(['S', 'M', 'L', 'XL'] as const).map((value) => ({ value, label: value }))} value={settings.LyricSize} />
            <ChoiceField favourite={fav.setting('LyricAlign')} label="Alignment" onChange={(LyricAlign) => update({ LyricAlign })} options={[{ value: 'Left', label: 'Left' }, { value: 'Center', label: 'Centre' }]} value={settings.LyricAlign} />
            <ChoiceField favourite={fav.setting('Highlight')} label="Highlight" onChange={(Highlight) => update({ Highlight })} options={[{ value: 'Lines', label: 'Line by line' }, { value: 'Words', label: 'Word by word' }]} value={settings.Highlight} />
            <ChoiceField favourite={fav.setting('RomanizeMode')} hint="For Japanese and Korean songs." label="Romanized lyrics" onChange={(RomanizeMode) => update({ RomanizeMode })} options={[{ value: 'Off', label: 'Off' }, { value: 'Below', label: 'Below' }, { value: 'Only', label: 'Only' }]} value={settings.RomanizeMode} />
            <div className="flex min-h-9 items-center justify-between gap-3">
              <span className="text-small text-ink">Font</span>
              <div className="w-48">
                <Select aria-label="Font" onChange={(LyricFont) => update({ LyricFont })} options={[{ value: '', label: 'Default' }, ...app.fonts.map((font) => ({ value: font, label: font }))]} searchable size="small" value={settings.LyricFont} />
              </div>
            </div>
          </div>
          <div className="grid content-start gap-0.5">
            <ColourField label="Current line" onChange={(LyricActiveColor) => update({ LyricActiveColor })} value={settings.LyricActiveColor} />
            {!settings.LyricActiveColor && <ChoiceField favourite={fav.setting('HighlightColor')} hint="When the colour is automatic." label="Automatic colour" onChange={(HighlightColor) => update({ HighlightColor })} options={[{ value: 'White', label: 'White' }, { value: 'Cover', label: 'From cover' }, { value: followsLighting, label: 'Active lighting' }]} value={settings.HighlightColor} />}
            {!settings.LyricActiveColor && settings.HighlightColor === followsLighting && (
              <div className="flex justify-end">
                <LinkedBadge />
              </div>
            )}
            <ColourField label="Other lines" onChange={(LyricInactiveColor) => update({ LyricInactiveColor })} value={settings.LyricInactiveColor} />
            <SliderField favourite={fav.setting('LyricGlow')} format={percent} label="Glow" max={1} min={0} onChange={(LyricGlow) => update({ LyricGlow })} step={0.05} value={settings.LyricGlow} />
          </div>
        </div>
        <Disclosure description="Spacing, visible lines and animation speed" title="Fine-tune">
          <div className="grid gap-0.5 p-4">
            <SliderField favourite={fav.setting('LyricLineSpacing')} format={percent} label="Line spacing" max={1.8} min={0.6} onChange={(LyricLineSpacing) => update({ LyricLineSpacing })} step={0.05} value={settings.LyricLineSpacing} />
            <SliderField favourite={fav.setting('LyricVisibleLines')} format={String} hint="Lines shown above and below the current one" label="Context lines" max={7} min={1} onChange={(LyricVisibleLines) => update({ LyricVisibleLines })} step={1} value={settings.LyricVisibleLines} />
            <SliderField favourite={fav.setting('LyricAnimation')} format={times} label="Animation speed" max={2} min={0.5} onChange={(LyricAnimation) => update({ LyricAnimation })} step={0.05} value={settings.LyricAnimation} />
          </div>
        </Disclosure>
      </div>
    </section>
  );
}
