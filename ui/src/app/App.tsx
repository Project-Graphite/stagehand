import { lazy, Suspense, useEffect, useState, type ComponentType } from 'react';
import { FavouriteMenu } from './FavouriteMenu.tsx';
import { HistoryMenu, UndoToast } from './History.tsx';
import { Search } from '../modules/search/index.ts';
import { UpdateBanner } from '../modules/update/index.ts';
import { AppShell, Badge, Banner, Button, type IconName } from '../shared/components/ui/index.ts';
import type { AppInfo } from '../shared/bridge/bridge.ts';
import { useStore } from '../shared/store/store.tsx';

const named = (load: () => Promise<Record<string, ComponentType>>, name: string) => lazy(() => load().then((module) => ({ default: module[name]! })));

const pages: { id: string; label: string; icon: IconName; Page: ComponentType; shown?: (app: AppInfo) => boolean }[] = [
  { id: 'home', label: 'Home', icon: 'home', Page: named(() => import('../modules/home/index.ts'), 'Home') },
  { id: 'screen', label: 'Case screen', icon: 'monitor', Page: named(() => import('../modules/screen/index.ts'), 'Screen') },
  { id: 'lights', label: 'Lighting', icon: 'sparkles', Page: named(() => import('../modules/lights/index.ts'), 'Lights') },
  { id: 'case-screens', label: 'Fans and cooler', icon: 'panel', Page: named(() => import('../modules/case-screens/index.ts'), 'CaseScreens') },
  { id: 'keyboard', label: 'Keyboard', icon: 'keyboard', Page: named(() => import('../modules/keyboard/index.ts'), 'Keyboard'), shown: (app) => !!app.keyboard },
  { id: 'microphone', label: 'Microphone', icon: 'mic', Page: named(() => import('../modules/microphone/index.ts'), 'Microphone') },
  { id: 'automations', label: 'Automations', icon: 'repeat', Page: named(() => import('../modules/automations/index.ts'), 'Automations') },
  { id: 'settings', label: 'Settings', icon: 'settings', Page: named(() => import('../modules/settings/index.ts'), 'Preferences') },
];

function currentPage() {
  return pages.find((page) => `#/${page.id}` === location.hash.split('?')[0]) ?? pages[0]!;
}

function Mark() {
  return (
    <svg aria-hidden="true" height="22" viewBox="0 0 24 24" width="22">
      <rect fill="var(--color-accent)" height="9" rx="2.5" width="20" x="2" y="7.5" />
      <rect fill="var(--color-accent-ink)" height="2" rx="1" width="9" x="5" y="11" />
    </svg>
  );
}

export function App() {
  const { app, saveError, dismissSaveError } = useStore();
  const [page, setPage] = useState(currentPage);

  useEffect(() => {
    const follow = () => {
      setPage(currentPage());
      window.scrollTo({ top: 0 });
    };
    window.addEventListener('hashchange', follow);
    return () => window.removeEventListener('hashchange', follow);
  }, []);

  return (
    <AppShell
      actions={
        <div className="flex items-center gap-2">
          <Search />
          <HistoryMenu />
          {app.lyricsScreen ? <Badge tone="live">Showing on {app.lyricsScreen.name}</Badge> : <Badge tone="wip">No lyrics screen</Badge>}
        </div>
      }
      brand={
        <>
          <Mark />
          Stagehand
        </>
      }
      items={pages.filter((item) => !item.shown || item.shown(app)).map((item) => ({ active: item.id === page.id, href: `#/${item.id}`, icon: item.icon, id: item.id, label: item.label }))}
    >
      <div className="mx-auto w-full max-w-default">
        <UpdateBanner />
        {saveError && (
          <div className="mb-4">
            <Banner
              action={
                <Button onClick={dismissSaveError} size="small" variant="text">
                  Dismiss
                </Button>
              }
              tone="danger"
              title="That change was not saved"
            >
              {saveError}
            </Banner>
          </div>
        )}
        <Suspense fallback={null}>
          <div className="animate-fade [animation-duration:var(--duration-fast)]" key={page.id}>
            <page.Page />
          </div>
        </Suspense>
      </div>
      <FavouriteMenu />
      <UndoToast />
    </AppShell>
  );
}
