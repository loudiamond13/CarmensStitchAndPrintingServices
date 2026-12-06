// SPEC-GAP: OfflineCard
// The offline boot over the app's real routes (W3; 14 D-15, D-29, D-32, D-33; plan 14-24), with MSW answering the API.
// Only a document's first session check can show the offline screen, so each test loads a fresh module graph.
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { expectNoAxeViolations } from '@/test/axe';
import { server } from '@/test/msw';

vi.setConfig({ testTimeout: 15_000 });

const OFFLINE_TITLE = "You're offline · CSPS Admin";

interface RefreshProbe {
  count: number;
}

/** Answers POST /api/v1/auth/refresh with the given reply. */
function answerRefresh(reply: () => Response): RefreshProbe {
  const probe: RefreshProbe = { count: 0 };
  server.use(
    http.post('*/api/v1/auth/refresh', () => {
      probe.count += 1;
      return reply();
    }),
  );
  return probe;
}

const noSession = (): Response =>
  HttpResponse.json(
    { title: 'Sign in again', status: 401 },
    { status: 401, headers: { 'Content-Type': 'application/problem+json' } },
  );

const serverDown = (): Response =>
  HttpResponse.json(
    { title: 'Service unavailable', status: 503, traceId: '00-trace-1' },
    { status: 503, headers: { 'Content-Type': 'application/problem+json' } },
  );

/** Opens `path` in a fresh copy of the app's router. */
async function open(path: string) {
  const { createMemoryRouter } = await import('react-router');
  const { RouterProvider } = await import('react-router/dom');
  const { discoverRoutes, routes } = await import('@/core/routes/router');
  const router = createMemoryRouter(routes, { initialEntries: [path], patchRoutesOnNavigation: discoverRoutes });
  render(<RouterProvider router={router} />);
  return router;
}

function goOffline(): void {
  vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(false);
}

async function expectOfflineScreen(): Promise<void> {
  const heading = await screen.findByRole('heading', { level: 1, name: "You're offline" }, { timeout: 10_000 });
  await waitFor(() => {
    expect(heading).toHaveFocus();
  });
  expect(screen.getAllByRole('heading', { level: 1 })).toHaveLength(1);
  expect(screen.getByText('CSPS Admin')).toBeInTheDocument();
  expect(
    screen.getByText('Orders and payments need a connection. Try again when you have signal.'),
  ).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Try Again' })).toBeInTheDocument();
  expect(screen.getByRole('status')).toHaveTextContent('');
  expect(document.querySelector('main#main')).not.toBeNull();
  expect(document.querySelector('main#main')?.closest('[data-theme="light"]')).not.toBeNull();
  // 14 D-33: never the update banner, and no picture or icon.
  expect(document.querySelector('[data-ui="update-banner"]')).toBeNull();
  const main = document.querySelector('main#main');
  expect(main?.querySelector('img, svg')).toBeNull();
  await waitFor(() => {
    expect(document.title).toBe(OFFLINE_TITLE);
  });
}

beforeEach(() => {
  vi.resetModules();
  document.title = '';
});

afterEach(() => {
  vi.restoreAllMocks();
});

describe('opening the staff app with no signal (W3)', () => {
  it('/admin/orders on an offline device shows the offline screen in place of the page, and asks nothing', async () => {
    const probe = answerRefresh(noSession);
    goOffline();

    const router = await open('/admin/orders');

    await expectOfflineScreen();
    expect(router.state.location.pathname).toBe('/admin/orders');
    expect(probe.count).toBe(0);
    expect(screen.queryByRole('navigation', { name: 'Admin' })).toBeNull();
    await expectNoAxeViolations(document.body);
  });

  it('/admin/login on an offline device shows the offline screen, not the sign-in form', async () => {
    goOffline();

    const router = await open('/admin/login');

    await expectOfflineScreen();
    expect(router.state.location.pathname).toBe('/admin/login');
    expect(screen.queryByRole('button', { name: 'Sign In' })).toBeNull();
    await expectNoAxeViolations(document.body);
  });

  it('a session check that gets no answer at all shows the offline screen', async () => {
    answerRefresh(() => HttpResponse.error());

    const router = await open('/admin/orders');

    await expectOfflineScreen();
    expect(router.state.location.pathname).toBe('/admin/orders');
  });

  it('on the sign-in page, a session check that gets no answer at all shows the offline screen', async () => {
    answerRefresh(() => HttpResponse.error());

    await open('/admin/login');

    await expectOfflineScreen();
    expect(screen.queryByRole('button', { name: 'Sign In' })).toBeNull();
  });

  it('a 503 answer keeps the admin error screen, not the offline screen', async () => {
    answerRefresh(serverDown);

    await open('/admin/orders');

    expect(await screen.findByText('Something went wrong', {}, { timeout: 10_000 })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: "You're offline" })).toBeNull();
  });

  it('on the sign-in page a 503 answer still opens the sign-in form', async () => {
    answerRefresh(serverDown);

    await open('/admin/login');

    expect(await screen.findByRole('button', { name: 'Sign In' }, { timeout: 10_000 })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: "You're offline" })).toBeNull();
  });

  it('the sign-in page asks for the session once at boot', async () => {
    const probe = answerRefresh(noSession);

    await open('/admin/login');

    expect(await screen.findByRole('button', { name: 'Sign In' }, { timeout: 10_000 })).toBeInTheDocument();
    expect(probe.count).toBe(1);
  });
});

describe('Try Again on the real routes (W3)', () => {
  it('still offline keeps the screen and says so; with the signal back the sign-in form opens', async () => {
    let reachable = false;
    const probe = answerRefresh(() => (reachable ? noSession() : HttpResponse.error()));
    const user = userEvent.setup();
    await open('/admin/login');
    await expectOfflineScreen();
    expect(probe.count).toBe(1);

    await user.click(screen.getByRole('button', { name: 'Try Again' }));
    await waitFor(() => {
      expect(screen.getByRole('status')).toHaveTextContent(
        'Still no signal. Check your mobile data or Wi-Fi, then try again.',
      );
    });
    expect(screen.getByRole('button', { name: 'Try Again' })).toHaveFocus();
    expect(probe.count).toBe(2);

    reachable = true;
    await user.click(screen.getByRole('button', { name: 'Try Again' }));

    expect(await screen.findByRole('button', { name: 'Sign In' }, { timeout: 10_000 })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: "You're offline" })).toBeNull();
    expect(probe.count).toBe(3);
  });

  it('asks the server even while the device still reports offline, so a stale reading cannot keep anyone out (WR-02)', async () => {
    let reachable = false;
    const probe = answerRefresh(() => (reachable ? noSession() : HttpResponse.error()));
    goOffline();
    const user = userEvent.setup();
    await open('/admin/login');
    await expectOfflineScreen();
    expect(probe.count).toBe(0);

    await user.click(screen.getByRole('button', { name: 'Try Again' }));
    await waitFor(() => {
      expect(screen.getByRole('status')).toHaveTextContent(
        'Still no signal. Check your mobile data or Wi-Fi, then try again.',
      );
    });
    expect(probe.count).toBe(1);

    reachable = true;
    await user.click(screen.getByRole('button', { name: 'Try Again' }));

    expect(await screen.findByRole('button', { name: 'Sign In' }, { timeout: 10_000 })).toBeInTheDocument();
    expect(probe.count).toBe(2);
  });
});
