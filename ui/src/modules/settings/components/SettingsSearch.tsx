import './settings-search.css';
import { Fragment, useEffect, useId, useMemo, useRef, useState } from 'react';
import { searchSettings, type SettingsEntry, type SettingsTab } from '../utils/settingsIndex.ts';
import { useStore } from '../../../shared/store/store.tsx';
import { Badge, Icon, IconButton, Kbd, Popover } from '../../../shared/components/ui/index.ts';

const labelOf = (element: HTMLElement) => (element.matches('h2') ? element : element.querySelector('.text-body'))?.textContent?.trim();

const locate = (text: string) => [...document.querySelectorAll<HTMLElement>('#settings-panel :is(.panel-row, .toggle-row, .panel, h2)')].find((element) => labelOf(element) === text);

function Marked({ text, words }: { text: string; words: string[] }) {
  const pattern = new RegExp(`(${words.map((word) => word.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('|')})`, 'ig');
  return (
    <>
      {text.split(pattern).map((part, index) => (
        <Fragment key={index}>{index % 2 === 1 ? <mark>{part}</mark> : part}</Fragment>
      ))}
    </>
  );
}

export function SettingsSearch({ tabs, onJump }: { tabs: { value: SettingsTab; label: string }[]; onJump: (tab: SettingsTab) => void }) {
  const { app } = useStore();
  const [query, setQuery] = useState('');
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(0);
  const field = useRef<HTMLDivElement>(null);
  const input = useRef<HTMLInputElement>(null);
  const poll = useRef(0);
  const listId = useId();
  const results = useMemo(() => searchSettings(query, new Map(tabs.map((tab) => [tab.value, tab.label])), (entry) => !entry.needs || app[entry.needs]), [query, tabs, app]);
  const words = query.toLowerCase().split(/\s+/).filter(Boolean);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (!(event.ctrlKey || event.metaKey) || event.shiftKey || event.altKey || event.key.toLowerCase() !== 'f') return;
      event.preventDefault();
      input.current?.focus();
      input.current?.select();
      setOpen(true);
    };
    document.addEventListener('keydown', onKeyDown);
    return () => {
      document.removeEventListener('keydown', onKeyDown);
      clearInterval(poll.current);
    };
  }, []);

  const reveal = (target: HTMLElement) => {
    target.scrollIntoView({ block: 'center', behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
    target.removeAttribute('data-found');
    void target.offsetWidth;
    target.setAttribute('data-found', '');
    target.querySelector<HTMLElement>('button, input, select, [role="switch"], [role="radio"]')?.focus({ preventScroll: true });
    window.setTimeout(() => target.removeAttribute('data-found'), 2000);
  };

  const jump = (entry: SettingsEntry) => {
    setQuery('');
    setOpen(false);
    onJump(entry.tab);
    clearInterval(poll.current);
    const deadline = Date.now() + 2500;
    poll.current = window.setInterval(() => {
      const target = locate(entry.label) ?? (Date.now() > deadline ? locate(entry.section) : undefined);
      if (target) reveal(target);
      if (target || Date.now() > deadline) clearInterval(poll.current);
    }, 60);
  };

  const shown = open && query.trim() !== '';

  return (
    <div className="relative w-72" ref={field}>
      <Icon className="pointer-events-none absolute top-1/2 left-2.5 -translate-y-1/2 text-muted" name="search" size={15} />
      <input
        aria-activedescendant={shown && results.length > 0 ? `${listId}-${active}` : undefined}
        aria-autocomplete="list"
        aria-controls={listId}
        aria-expanded={shown}
        aria-label="Search settings"
        autoComplete="off"
        className="field pr-14 pl-8"
        data-size="small"
        onChange={(event) => {
          setQuery(event.target.value);
          setActive(0);
          setOpen(true);
        }}
        onFocus={() => setOpen(true)}
        onKeyDown={(event) => {
          if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault();
            setActive((current) => (results.length === 0 ? 0 : (current + (event.key === 'ArrowDown' ? 1 : -1) + results.length) % results.length));
          } else if (event.key === 'Enter' && shown && results[active]) {
            event.preventDefault();
            jump(results[active]);
          } else if (event.key === 'Escape') {
            setQuery('');
            input.current?.blur();
          }
        }}
        placeholder="Search settings"
        ref={input}
        role="combobox"
        type="text"
        value={query}
      />
      <div className="absolute top-1/2 right-1 -translate-y-1/2">
        {query ? (
          <IconButton
            icon="x"
            label="Clear the search"
            onClick={() => {
              setQuery('');
              input.current?.focus();
            }}
            size="small"
          />
        ) : (
          <span className="pointer-events-none mr-1.5 block">
            <Kbd>Ctrl F</Kbd>
          </span>
        )}
      </div>
      {shown && (
        <Popover align="end" anchor={field} className="w-[26rem] max-w-[calc(100vw-2rem)]" minWidth={false} onClose={() => setOpen(false)}>
          <div aria-label="Matching settings" id={listId} onMouseDown={(event) => event.preventDefault()} role="listbox">
            {results.length === 0 ? (
              <p className="grid gap-0.5 px-3 py-4 text-small text-muted" role="status">
                <span className="text-ink">No settings match “{query.trim()}”</span>
                <span>Try one word, such as “colour”, “timing” or “mic”.</span>
              </p>
            ) : (
              results.map((entry, index) => (
                <button
                  aria-selected={index === active}
                  className="pop-item search-item"
                  data-active={index === active}
                  id={`${listId}-${index}`}
                  key={`${entry.tab}-${entry.section}-${entry.label}`}
                  onClick={() => jump(entry)}
                  onMouseMove={() => setActive(index)}
                  role="option"
                  style={{ animationDelay: `${index * 18}ms` }}
                  type="button"
                >
                  <span className="grid min-w-0 text-left">
                    <span className="truncate text-body">
                      <Marked text={entry.label} words={words} />
                    </span>
                    <span className="truncate text-micro text-muted">{[entry.section, entry.description].filter(Boolean).join(' · ')}</span>
                  </span>
                  <Badge>{tabs.find((tab) => tab.value === entry.tab)?.label}</Badge>
                </button>
              ))
            )}
          </div>
        </Popover>
      )}
    </div>
  );
}
