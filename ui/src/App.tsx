import { AppShell, Badge, Sidebar, type IconName } from '@project-graphite/ui';
import { useEffect, useState, type ComponentType } from 'react';
import { Automations } from './pages/Automations.tsx';
import { Home } from './pages/Home.tsx';
import { Lights } from './pages/Lights.tsx';
import { Preferences } from './pages/Preferences.tsx';
import { Screen } from './pages/Screen.tsx';
import { useStore } from './store.tsx';

const pages: { id: string; label: string; icon: IconName; Page: ComponentType }[] = [
  { id: 'home', label: 'Home', icon: 'home', Page: Home },
  { id: 'screen', label: 'Screen', icon: 'monitor', Page: Screen },
  { id: 'lights', label: 'Lights', icon: 'sparkles', Page: Lights },
  { id: 'automations', label: 'Automations', icon: 'repeat', Page: Automations },
  { id: 'settings', label: 'Settings', icon: 'settings', Page: Preferences },
];

function currentPage() {
  return pages.find((page) => `#/${page.id}` === location.hash) ?? pages[0]!;
}

function Mark() {
  return (
    <svg aria-hidden="true" height="22" viewBox="0 0 24 24" width="22">
      <rect fill="var(--color-ink)" height="8" rx="2" width="20" x="2" y="8" />
      <rect fill="var(--color-paper)" height="2" rx="1" width="10" x="5" y="11" />
    </svg>
  );
}

export function App() {
  const { app } = useStore();
  const [page, setPage] = useState(currentPage);

  useEffect(() => {
    const follow = () => {
      setPage(currentPage());
      window.scrollTo({ top: 0 });
    };
    window.addEventListener('hashchange', follow);
    return () => window.removeEventListener('hashchange', follow);
  }, []);

  const items = pages.map((item) => ({ active: item.id === page.id, href: `#/${item.id}`, icon: item.icon, label: item.label }));

  return (
    <AppShell
      actions={
        app.lyricsScreen ? (
          <Badge tone="live">Showing on {app.lyricsScreen.name}</Badge>
        ) : (
          <Badge tone="wip">No lyrics screen</Badge>
        )
      }
      brand={{ href: '#/home', mark: <Mark />, name: 'Stagehand' }}
      nav={[]}
      sidebar={<Sidebar label="Stagehand" sections={[{ items }]} />}
      tabs={items}
    >
      <div className="mx-auto w-full max-w-default">
        <page.Page />
      </div>
    </AppShell>
  );
}
