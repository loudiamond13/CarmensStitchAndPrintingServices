import { RouterProvider } from 'react-router/dom';
// The self-hosted brand fonts (PERF-05, R-33) load through app.css: their @font-face rules are in ui/base.css.
// SPEC-DEVIATION: D-33 (only app.css is imported). App. D.6 also imports globals.css plus the CSPS component and screen
// stylesheets; under D-33 the single Tailwind entry is the only app stylesheet.
import '@/ui/app.css';
import { router } from '@/core/routes/router';

// WEB-05: React Router logs a render error its route ErrorBoundary caught unless RouterProvider has an onError, so it
// is silenced in production.
const silent = (): void => undefined;

// SPEC-DEVIATION: D-19 (research Pattern 2) the data router replaces App. D.6's <BrowserRouter> and LinkProvider.
export function App() {
  return <RouterProvider router={router} {...(import.meta.env.PROD ? { onError: silent } : {})} />;
}
