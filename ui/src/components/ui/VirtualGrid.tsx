import { useEffect, useLayoutEffect, useRef, useState, type ReactNode } from 'react';

export function VirtualGrid<T>({ items, getKey, minWidth, gap = 12, rowHeight, height, label, render }: {
  items: T[];
  getKey: (item: T) => string;
  minWidth: number;
  gap?: number;
  rowHeight: (cellWidth: number) => number;
  height: string;
  label: string;
  render: (item: T, cellWidth: number, cellHeight: number) => ReactNode;
}) {
  const scroller = useRef<HTMLDivElement>(null);
  const frame = useRef(0);
  const [box, setBox] = useState({ width: 0, height: 0 });
  const [top, setTop] = useState(0);

  useLayoutEffect(() => {
    const element = scroller.current!;
    const measure = () => setBox({ width: element.clientWidth, height: element.clientHeight });
    measure();
    const observer = new ResizeObserver(measure);
    observer.observe(element);
    return () => {
      observer.disconnect();
      cancelAnimationFrame(frame.current);
    };
  }, []);

  useEffect(() => {
    scroller.current!.scrollTop = 0;
    setTop(0);
  }, [items]);

  const columns = Math.max(1, Math.floor((box.width + gap) / (minWidth + gap)));
  const cellWidth = (box.width - gap * (columns - 1)) / columns;
  const cellHeight = rowHeight(cellWidth);
  const stride = cellHeight + gap;
  const rows = Math.ceil(items.length / columns);
  const first = Math.max(0, Math.floor(top / stride) - 2);
  const last = Math.min(rows, Math.ceil((top + box.height) / stride) + 2);
  const visible = box.width > 0 ? items.slice(first * columns, last * columns) : [];

  return (
    <div
      aria-label={label}
      className="overflow-y-auto rounded-(--radius-panel)"
      onScroll={(event) => {
        const next = event.currentTarget.scrollTop;
        cancelAnimationFrame(frame.current);
        frame.current = requestAnimationFrame(() => setTop(next));
      }}
      ref={scroller}
      role="list"
      style={{ height }}
    >
      <div className="relative" style={{ height: Math.max(0, rows * stride - gap) }}>
        {visible.map((item, offset) => {
          const index = first * columns + offset;
          return (
            <div key={getKey(item)} role="listitem" style={{ position: 'absolute', width: cellWidth, height: cellHeight, transform: `translate(${(index % columns) * (cellWidth + gap)}px, ${Math.floor(index / columns) * stride}px)` }}>
              {render(item, cellWidth, cellHeight)}
            </div>
          );
        })}
      </div>
    </div>
  );
}
