import '@fontsource-variable/inter';
import '@fontsource/ibm-plex-mono/400.css';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { HashRouter } from 'react-router';
import { App } from './app/App';
import { localization } from './i18n';
import './styles/theme.css';

void localization.then(() => {
  const root = document.getElementById('root');
  if (!root) throw new Error('WireVanta root is missing');
  const queryClient = new QueryClient();
  createRoot(root).render(
    <StrictMode>
      <QueryClientProvider client={queryClient}>
        <HashRouter>
          <App />
        </HashRouter>
      </QueryClientProvider>
    </StrictMode>,
  );
});
