import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App.tsx';
import './index.css';
import { StoreProvider } from './shared/store/store.tsx';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <StoreProvider fallback={null}>
      <App />
    </StoreProvider>
  </StrictMode>,
);
