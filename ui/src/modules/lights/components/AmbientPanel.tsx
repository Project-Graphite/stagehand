import './ambient.css';
import { useEffect, useState, type CSSProperties } from 'react';
import { Row, SectionHeading, Select, Toggle } from '../../../shared/components/ui/index.ts';
import { Range } from '../../../shared/components/Controls.tsx';
import { host, type AmbientPreview } from '../../../shared/bridge/bridge.ts';
import { useStore } from '../../../shared/store/store.tsx';

const sides = ['top', 'bottom', 'left', 'right'] as const;
const placeholder = Array.from({ length: 10 }, () => '');

function useAmbientPreview() {
  const [preview, setPreview] = useState<AmbientPreview | null>(null);
  const [failed, setFailed] = useState(false);
  useEffect(() => {
    let stopped = false;
    let timer = 0;
    const poll = async () => {
      try {
        const next = await host.call('ambient.preview');
        if (!stopped) {
          setPreview(next);
          setFailed(false);
        }
      } catch {
        if (!stopped) setFailed(true);
      }
      if (!stopped) timer = window.setTimeout(poll, document.hidden ? 1500 : 250);
    };
    void poll();
    return () => {
      stopped = true;
      window.clearTimeout(timer);
    };
  }, []);
  return { preview, failed };
}

function ScreenPreview({ preview, failed }: { preview: AmbientPreview | null; failed: boolean }) {
  const state = failed ? 'failed' : !preview ? 'loading' : preview.available ? 'live' : 'paused';
  const bars = preview?.available ? preview.bars : undefined;
  return (
    <div aria-label="Live preview of the colours taken from the screen edges" className="ambient-screen" data-state={state} role="img">
      {sides.map((side) => (
        <div aria-hidden="true" className="ambient-edge" data-side={side} key={side}>
          {(preview?.available ? preview[side] ?? placeholder : placeholder).map((colour, index) => (
            <i key={index} style={colour ? ({ ['--cell' as string]: colour } as CSSProperties) : undefined} />
          ))}
        </div>
      ))}
      <div className="ambient-picture">
        {bars && bars.y > 0 && <b style={{ inset: `0 0 ${(1 - bars.y) * 100}% 0` }} />}
        {bars && bars.y + bars.height < 1 && <b style={{ inset: `${(bars.y + bars.height) * 100}% 0 0 0` }} />}
        {bars && bars.x > 0 && <b style={{ inset: `0 ${(1 - bars.x) * 100}% 0 0` }} />}
        {bars && bars.x + bars.width < 1 && <b style={{ inset: `0 0 0 ${(bars.x + bars.width) * 100}%` }} />}
        {state === 'paused' && <span>The screen can't be captured right now. It may be locked or showing a protected full-screen app. The lights resume on their own.</span>}
        {state === 'failed' && <span>Stagehand couldn't read the screen. It will keep trying.</span>}
      </div>
    </div>
  );
}

export function AmbientPanel() {
  const { settings, update } = useStore();
  const { preview, failed } = useAmbientPreview();
  const monitors = preview?.monitors ?? [];
  const display = settings.AmbientDisplay || monitors.find((monitor) => monitor.primary)?.id || '';

  return (
    <div className="grid gap-6">
      <div className="grid gap-2.5">
        <SectionHeading description="The case lights take their colours from the edges of your screen: the left side of the case from the left edge, the RAM from the right, the graphics card from the bottom and everything else from the whole picture. Music sync takes over while music plays." title="Ambient" />
        <div className="panel-rows">
          <Toggle checked={settings.Ambient} label="Light the case from the screen" onChange={(Ambient) => update({ Ambient })} />
        </div>
      </div>

      <div className="grid gap-2.5">
        <SectionHeading description="What Stagehand sees along each edge, after your saturation and brightness choices. Dimmed bands are black bars it ignores." title="Preview" />
        <ScreenPreview failed={failed} preview={preview} />
      </div>

      <div className="grid gap-2.5">
        <SectionHeading title="Tuning" />
        <div className="panel-rows">
          <Row hint="The screen the colours are taken from." label="Monitor">
            <Select label="Monitor" onChange={(AmbientDisplay) => update({ AmbientDisplay })} options={monitors.map((monitor) => ({ value: monitor.id, label: monitor.label }))} placeholder="Looking for screens…" value={display} />
          </Row>
          <Row hint="How slowly the lights follow a change. Higher hides flicker, lower reacts faster." label="Smoothing">
            <Range format={(value) => `${value.toFixed(2)} s`} label="Smoothing" max={1} min={0.05} onChange={(AmbientSmoothing) => update({ AmbientSmoothing })} step={0.05} value={settings.AmbientSmoothing} />
          </Row>
          <Row hint="Makes washed-out colours richer on the lights." label="Saturation">
            <Range format={(value) => `${value.toFixed(1)}×`} label="Saturation" max={2.5} min={1} onChange={(AmbientSaturation) => update({ AmbientSaturation })} step={0.1} value={settings.AmbientSaturation} />
          </Row>
          <Row hint="The brightest the lights are allowed to get." label="Brightness cap">
            <Range format={(value) => `${Math.round(value * 100)}%`} label="Brightness cap" max={1} min={0.1} onChange={(AmbientBrightness) => update({ AmbientBrightness })} step={0.05} value={settings.AmbientBrightness} />
          </Row>
          <Row hint="How often the screen is read. Higher is smoother and uses a little more of the processor." label="Update rate">
            <Range format={(value) => `${value} per second`} label="Update rate" max={60} min={10} onChange={(AmbientFps) => update({ AmbientFps })} step={5} value={settings.AmbientFps} />
          </Row>
          <Toggle checked={settings.AmbientBlackBars} description="Skips the black bars above and below films, so they don't dim the lights." label="Ignore black bars" onChange={(AmbientBlackBars) => update({ AmbientBlackBars })} />
        </div>
      </div>
    </div>
  );
}
