import { useEffect, useState, type ReactNode } from 'react';
import { IconButton } from './Button.tsx';
import { Icon, type IconName } from './Icon.tsx';

export interface NavItem {
  id: string;
  label: string;
  icon: IconName;
  href: string;
  active: boolean;
}

const narrow = '(max-width: 899px)';

function useRail() {
  const [chosen, setChosen] = useState(() => {
    try {
      return localStorage.getItem('rail') === '1';
    } catch {
      return false;
    }
  });
  const [small, setSmall] = useState(() => matchMedia(narrow).matches);
  useEffect(() => {
    const query = matchMedia(narrow);
    const follow = () => setSmall(query.matches);
    query.addEventListener('change', follow);
    return () => query.removeEventListener('change', follow);
  }, []);
  const toggle = () => {
    setChosen(!chosen);
    try {
      localStorage.setItem('rail', chosen ? '0' : '1');
    } catch {
      return;
    }
  };
  return { rail: small || chosen, forced: small, toggle };
}

export function AppShell({ brand, items, actions, children }: { brand: ReactNode; items: NavItem[]; actions?: ReactNode; children: ReactNode }) {
  const { rail, forced, toggle } = useRail();
  return (
    <>
      <header className="app-header sticky top-0 z-40 flex h-(--header-height) items-center gap-3 border-b border-line-soft bg-paper px-3">
        <IconButton disabled={forced} icon="panelLeft" label={rail ? 'Expand the sidebar' : 'Collapse the sidebar'} onClick={toggle} />
        <div className="flex items-center gap-2.5 text-h3">{brand}</div>
        <div className="ml-auto">{actions}</div>
      </header>
      <div className="shell" data-rail={rail}>
        <nav aria-label="Pages" className="sidebar">
          {items.map((item) => (
            <a aria-current={item.active ? 'page' : undefined} className="nav-item" href={item.href} key={item.id} title={rail ? item.label : undefined}>
              <Icon className="shrink-0" name={item.icon} size={18} />
              <span className={rail ? 'sr-only' : 'text-body'}>{item.label}</span>
            </a>
          ))}
        </nav>
        <main className="min-w-0 px-8 pt-6 pb-16">{children}</main>
      </div>
    </>
  );
}
