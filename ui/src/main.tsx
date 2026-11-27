import { UiProvider, type UiLinkProps } from '@project-graphite/ui';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './App.tsx';
import './index.css';
import { StoreProvider } from './store.tsx';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <UiProvider link={(props: UiLinkProps) => <a {...props} />}>
      <StoreProvider fallback={null}>
        <App />
      </StoreProvider>
    </UiProvider>
  </StrictMode>,
);
