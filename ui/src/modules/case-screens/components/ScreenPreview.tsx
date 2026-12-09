import type { ScreenPreview as Preview } from '../../../shared/bridge/bridge.ts';

export function ScreenPreview({ preview, overlay, ratio, label }: { preview: Preview | null; overlay?: string | null; ratio: string; label: string }) {
  return (
    <div aria-label={label} className="screen-preview" role="img" style={{ aspectRatio: ratio }}>
      {preview?.video ? <video autoPlay key={preview.url} loop muted playsInline src={preview.url} /> : preview && <img alt="" key={preview.url} src={preview.url} />}
      {overlay && <img alt="" className="screen-preview-overlay" src={overlay} />}
      {!preview && !overlay && <span className="text-small text-muted">No preview available</span>}
    </div>
  );
}
