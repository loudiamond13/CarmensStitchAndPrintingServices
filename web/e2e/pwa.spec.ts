// The staff worker in a real browser (PERF-06; 14 D-12, D-13, D-33, D-41, plan 14-22). It runs in its own Chromium project, chromium-service-worker (14 D-162). The worker is
// registered by the admin layouts and nothing else: it controls /admin and the pages under it, keeps no /api answer and
// no signed-in page on the device, and a public page neither registers it nor keeps the staff app's head tags. A new
// version shows the update banner, and Reload reloads only the tab where it was pressed (plan 14-23). With no signal the
// app shell opens to the offline screen, and Try Again checks again (plan 14-24). The other specs
// may run with the worker blocked (see playwright.config.ts); this one always lets it run.
import { randomUUID } from 'node:crypto';
import { readFileSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import type { Page } from '@playwright/test';
import { signInFreshStaff } from './auth.ts';
import { createPhotoHostLock } from './photo-host-lock.ts';
import { expect, expectNoAxeViolations, test } from './fixtures.ts';
import { manilaDate, NO_SIDEWAYS_SCROLL } from './helpers.ts';
import { BASKETBALL_JERSEY_ID, createOrder } from './testing-api.ts';

test.use({ serviceWorkers: 'allow' });

interface CacheEntry {
  readonly cache: string;
  readonly path: string;
  readonly type: string | null;
}

/** Waits for the worker to be active for the page's scope and returns that scope. The install precaches the app files first. */
async function activeScope(page: Page): Promise<string> {
  const scope: unknown = await page.evaluate(
    `navigator.serviceWorker.ready.then((registration) => registration.scope)`,
  );
  if (typeof scope !== 'string') {
    throw new Error('The service worker never became active.');
  }
  return scope;
}

/** Every response in every cache of the page's origin: the cache, the URL path and the content type. */
async function cachedEntries(page: Page): Promise<CacheEntry[]> {
  const entries: unknown = await page.evaluate(`(async () => {
    const found = [];
    for (const name of await caches.keys()) {
      const cache = await caches.open(name);
      for (const request of await cache.keys()) {
        const response = await cache.match(request);
        found.push({
          cache: name,
          path: new URL(request.url).pathname,
          type: response === undefined ? null : response.headers.get('content-type'),
        });
      }
    }
    return found;
  })()`);
  if (!Array.isArray(entries)) {
    throw new Error('The cache listing was not a list.');
  }
  return entries as CacheEntry[];
}

/** The worker that controls the page, as `{ script, scope }`, or null when none does. */
async function controller(page: Page): Promise<{ script: string; scope: string } | null> {
  const value: unknown = await page.evaluate(`(async () => {
    const active = navigator.serviceWorker.controller;
    if (active === null) {
      return null;
    }
    const registration = await navigator.serviceWorker.getRegistration();
    return { script: active.scriptURL, scope: registration === undefined ? '' : registration.scope };
  })()`);
  return value as { script: string; scope: string } | null;
}

const MANIFEST_LINK = 'link[rel="manifest"]';
const APPLE_ICON = 'link[rel="apple-touch-icon"]';

test('@pwa the worker installs from the sign-in screen and controls /admin and the pages under it', async ({
  page,
  request,
  guard,
}) => {
  await signInFreshStaff(page, request, guard);
  const origin = new URL(page.url()).origin;
  expect(await activeScope(page)).toBe(`${origin}/admin`);

  // A page that loads after the worker is active is controlled: the dashboard at /admin itself, and a page below it.
  for (const path of ['/admin', '/admin/orders']) {
    await page.goto(path);
    await expect(page.getByRole('navigation', { name: 'Admin' })).toBeVisible();
    const active = await controller(page);
    expect(active, `no worker controls ${path}`).not.toBeNull();
    expect(active?.script).toBe(`${origin}/sw.js`);
    expect(active?.scope.endsWith('/admin')).toBe(true);
  }
});

test('@pwa after signed-in use the caches hold no /api answer and no page but the app shell, and /api fails offline', async ({
  page,
  request,
  guard,
}) => {
  await signInFreshStaff(page, request, guard);
  await activeScope(page);

  const number = `ORD-2214-${randomUUID().replaceAll('-', '').slice(0, 6).toUpperCase()}`;
  await createOrder(request, {
    number,
    customerName: 'E2E Worker Customer',
    teamName: 'E2E Worker Team',
    orderDate: manilaDate(-1),
    dueDate: manilaDate(7),
    items: [
      {
        productTypeId: BASKETBALL_JERSEY_ID,
        description: 'E2E worker jersey',
        quantity: 2,
        unitPrice: 500,
        sizeVariant: 'S-XL',
      },
    ],
  });

  // Signed-in use under the worker: the dashboard, the Orders list and one order page, each as a full page load.
  await page.goto('/admin');
  await expect(page.getByRole('searchbox', { name: 'Search', exact: true })).toBeVisible();
  await page.goto(`/admin/orders?q=${number}`);
  const card = page.getByRole('article').filter({ hasText: number });
  await expect(card).toHaveCount(1);
  await card.getByRole('button', { name: `View order ${number}`, exact: true }).click();
  await expect(page.getByRole('heading', { level: 1, name: number })).toBeVisible();
  await page.reload();
  await expect(page.getByRole('heading', { level: 1, name: number })).toBeVisible();

  const entries = await cachedEntries(page);
  expect(entries.length, 'the worker precached the app files').toBeGreaterThan(0);
  expect(entries.filter((entry) => entry.path.includes('/api/'))).toEqual([]);
  const pages = entries.filter((entry) => (entry.type ?? '').startsWith('text/html'));
  expect(pages.map((entry) => entry.path)).toEqual(['/admin/app-shell']);

  // Offline, an /api request fails: nothing answers it from a cache.
  guard.expectFailure('/api/v1/site-settings');
  // Let the page's photo downloads finish first, so cutting the signal does not fail them (14 D-165).
  await page.waitForLoadState('networkidle');
  await page.context().setOffline(true);
  try {
    const outcome: unknown = await page.evaluate(
      `fetch('/api/v1/site-settings').then(() => 'answered', () => 'failed')`,
    );
    expect(outcome).toBe('failed');
  } finally {
    await page.context().setOffline(false);
  }
});

test('@pwa a public page registers no worker and loads no worker file', async ({ page }) => {
  const workerRequests: string[] = [];
  page.on('request', (seen) => {
    if (/\/(sw|workbox-[\w-]+)\.js$/.test(new URL(seen.url()).pathname)) {
      workerRequests.push(seen.url());
    }
  });
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await page.goto('/privacy');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  const registrations: unknown = await page.evaluate(
    `navigator.serviceWorker.getRegistrations().then((list) => list.length)`,
  );
  expect(registrations).toBe(0);
  expect(await controller(page)).toBeNull();
  expect(workerRequests).toEqual([]);
});

test('@pwa the staff app head tags follow the person into the portal and back to a public page', async ({
  page,
  guard,
}) => {
  // Opening the sign-in page asks the refresh cookie for a session first; with none that answer is a 401.
  guard.expectStatus('/api/v1/auth/refresh', 401);
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await expect(page.locator(MANIFEST_LINK)).toHaveCount(0);

  // A client-side move: no page load, so the server's tags are not there and the layout adds them.
  await page.evaluate(`window.cspsSameDocument = true`);
  await page.getByRole('link', { name: 'Staff Login' }).click();
  await expect(page).toHaveURL(/\/admin\/login$/);
  await expect(page.getByRole('button', { name: 'Sign In' })).toBeVisible();
  expect(await page.evaluate(`window.cspsSameDocument === true`), 'the move was client-side').toBe(true);
  await expect(page.locator(MANIFEST_LINK)).toHaveAttribute('href', '/manifest.webmanifest');
  await expect(page.locator('meta[name="theme-color"]')).toHaveAttribute('content', '#572e2b');
  await expect(page.locator(APPLE_ICON)).toHaveAttribute('href', '/pwa/apple-touch-icon-180.png');
  await expect(page.locator('meta[name="apple-mobile-web-app-title"]')).toHaveAttribute('content', 'CSPS Admin');

  // Back to the public site by the sign-in screen's own link: the staff tags go.
  await page.getByRole('link', { name: 'Back to the CSPS website' }).click();
  await expect(page).toHaveURL(/\/$/);
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  expect(await page.evaluate(`window.cspsSameDocument === true`), 'the move back was client-side').toBe(true);
  await expect(page.locator(MANIFEST_LINK)).toHaveCount(0);
  await expect(page.locator(APPLE_ICON)).toHaveCount(0);
  await expect(page.locator('meta[name="theme-color"]')).toHaveCount(0);
  await expect(page.locator('meta[name="apple-mobile-web-app-title"]')).toHaveCount(0);
});

// The W2 update banner (14 D-14, D-27; plan 14-23). Playwright cannot route the browser's own fetch of the worker script
// (neither context.route nor a browser-level CDP Fetch sees it), so a new version is made on disk: the host serves the
// e2e build's sw.js with no-cache, and one comment line added to it is a changed worker the browser installs and leaves
// waiting. Every other spec blocks the worker, and each update test runs whole under a lock across workers (copies of
// these tests may run side by side), so no update test sees another's change. The built file is put back at the end.

const BANNER = { name: 'A new version is available.' } as const;
const WORKER_FILE = fileURLToPath(new URL('../.e2e-dist/sw.js', import.meta.url));
const NEW_VERSION_LINE = /\n\/\/ e2e new version [\da-f-]+\n/g;

const workerScriptLock = createPhotoHostLock({
  directory: path.join(fileURLToPath(new URL('..', import.meta.url)), '.locks', 'worker-script.lock'),
  pollMs: 250,
  waitLimitMs: 3 * 60 * 1000,
  staleAfterMs: 2 * 60 * 1000,
  heartbeatMs: 30 * 1000,
  name: 'worker script',
});

/**
 * Runs a whole update test under the lock, from its first page load, so the worker it installs is the built one. The test
 * calls `serveNewVersion` when the host should start serving the built worker with one extra comment line. The built file
 * is put back at the end.
 */
async function withWorkerScript(work: (serveNewVersion: () => void) => Promise<void>): Promise<void> {
  // Up to 3 minutes for the lock, on top of the sign-in and the test itself.
  test.setTimeout(Math.max(test.info().timeout, 300_000));
  await workerScriptLock.withLock(async () => {
    // Strips a line an interrupted run may have left, so the file is the built one.
    const built = readFileSync(WORKER_FILE, 'utf8').replace(NEW_VERSION_LINE, '');
    writeFileSync(WORKER_FILE, built);
    try {
      await work(() => {
        writeFileSync(WORKER_FILE, `${built}\n// e2e new version ${randomUUID()}\n`);
      });
    } finally {
      writeFileSync(WORKER_FILE, built);
    }
  });
}

/** Asks the browser to look for a new worker now, as the hourly check would. */
async function checkForUpdate(page: Page): Promise<void> {
  await page.evaluate(`navigator.serviceWorker.getRegistration().then((registration) => registration.update())`);
}

/** Whether the page's registration has a worker waiting. */
async function hasWaitingWorker(page: Page): Promise<boolean> {
  return await page.evaluate(
    `navigator.serviceWorker.getRegistration().then((registration) => registration.waiting !== null)`,
  );
}

/** Marks the page, so a reload is seen: the mark is gone after one. */
async function markPage(page: Page): Promise<void> {
  await page.evaluate(`window.cspsSameDocument = true`);
}

async function stillMarked(page: Page): Promise<boolean> {
  return await page.evaluate(`window.cspsSameDocument === true`);
}

test('@pwa a new version shows the banner, and Reload brings it to the tab', async ({ page, request, guard }) => {
  await withWorkerScript(async (serveNewVersion) => {
    await signInFreshStaff(page, request, guard);
    await activeScope(page);
    await page.goto('/admin/orders');
    await expect(page.getByRole('navigation', { name: 'Admin' })).toBeVisible();
    const banner = page.getByRole('region', BANNER);
    await expect(banner).toHaveCount(0);
    expect(await page.locator('[data-ui="update-banner"]').boundingBox()).toMatchObject({ height: 0 });

    serveNewVersion();
    await checkForUpdate(page);

    await expect(banner).toBeVisible({ timeout: 30_000 });
    await expect(banner.getByText('Save your work first, then reload.')).toBeVisible();
    expect(await hasWaitingWorker(page)).toBe(true);
    // The banner never takes focus.
    expect(await page.evaluate(`document.activeElement === document.body`)).toBe(true);

    await markPage(page);
    await banner.getByRole('button', { name: 'Reload' }).click();

    await expect.poll(() => stillMarked(page).catch(() => true), { timeout: 30_000 }).toBe(false);
    await expect(page.getByRole('navigation', { name: 'Admin' })).toBeVisible();
    await expect(banner).toHaveCount(0);
    expect(await hasWaitingWorker(page)).toBe(false);
    expect(await controller(page)).not.toBeNull();
  });
});

test('@pwa with two tabs open, Reload in one reloads only that tab, and the second tab keeps its banner and its typing', async ({
  page,
  context,
  request,
  guard,
}) => {
  await withWorkerScript(async (serveNewVersion) => {
    await signInFreshStaff(page, request, guard);
    await activeScope(page);
    await page.goto('/admin/orders/new');
    const tabB = await context.newPage();
    await tabB.goto('/admin/orders/new');
    await expect(page.getByLabel(/^Customer name/)).toBeVisible();
    await expect(tabB.getByLabel(/^Customer name/)).toBeVisible();
    await tabB.getByLabel(/^Customer name/).fill('E2E Tab B Customer');

    serveNewVersion();
    await checkForUpdate(page);
    await expect(page.getByRole('region', BANNER)).toBeVisible({ timeout: 30_000 });
    await expect(tabB.getByRole('region', BANNER)).toBeVisible({ timeout: 30_000 });

    await markPage(page);
    await markPage(tabB);
    await page.getByRole('region', BANNER).getByRole('button', { name: 'Reload' }).click();

    // Tab A reloads on the new version.
    await expect.poll(() => stillMarked(page).catch(() => true), { timeout: 30_000 }).toBe(false);
    await expect(page.getByLabel(/^Customer name/)).toBeVisible();
    await expect(page.getByRole('region', BANNER)).toHaveCount(0);

    // Tab B was not reloaded: the banner and the typed name are still there.
    expect(await stillMarked(tabB)).toBe(true);
    await expect(tabB.getByRole('region', BANNER)).toBeVisible();
    await expect(tabB.getByLabel(/^Customer name/)).toHaveValue('E2E Tab B Customer');
    expect(await hasWaitingWorker(tabB)).toBe(false);

    // Nothing waits any more, so Reload in tab B just reloads tab B.
    await tabB.getByRole('region', BANNER).getByRole('button', { name: 'Reload' }).click();
    await expect.poll(() => stillMarked(tabB).catch(() => true), { timeout: 30_000 }).toBe(false);
    await expect(tabB.getByLabel(/^Customer name/)).toBeVisible();
    await expect(tabB.getByRole('region', BANNER)).toHaveCount(0);
  });
});

test('@pwa the banner at 320 px keeps Reload beside the text, scrolls nothing sideways and has no axe finding', async ({
  page,
  request,
  guard,
}) => {
  const banner = page.getByRole('region', BANNER);
  await withWorkerScript(async (serveNewVersion) => {
    await signInFreshStaff(page, request, guard);
    await activeScope(page);
    await page.setViewportSize({ width: 320, height: 800 });
    await page.goto('/admin/orders');
    serveNewVersion();
    await checkForUpdate(page);
    await expect(banner).toBeVisible({ timeout: 30_000 });
  });

  expect(await page.evaluate(NO_SIDEWAYS_SCROLL)).toBe(true);
  const box = await banner.boundingBox();
  const button = await banner.getByRole('button', { name: 'Reload' }).boundingBox();
  const message = await banner.getByText(BANNER.name).boundingBox();
  expect(box).not.toBeNull();
  expect(button).not.toBeNull();
  expect(message).not.toBeNull();
  if (box !== null && button !== null && message !== null) {
    expect(button.x + button.width).toBeLessThanOrEqual(box.x + box.width);
    // Reload sits beside the text, not under it.
    expect(message.x + message.width).toBeLessThanOrEqual(button.x);
    expect(button.y).toBeLessThan(box.y + box.height / 2);
    expect(button.height).toBeGreaterThanOrEqual(44);
  }
  await expectNoAxeViolations(page);
});

// IN-02 (wave 4 review): the sign-in page fits the window without the banner, and the banner must not make it scroll.
test('@pwa the banner on the sign-in page adds no vertical scroll, and the page still fills the window', async ({
  page,
  guard,
}) => {
  // Opening a sign-in page asks the refresh cookie for a session first; with none that answer is a 401.
  guard.expectStatus('/api/v1/auth/refresh', 401);
  const banner = page.getByRole('region', BANNER);
  const pageSize = `({ scrollHeight: document.documentElement.scrollHeight, innerHeight: window.innerHeight,
    frameBottom: Math.round(document.querySelector('main#main').parentElement.getBoundingClientRect().bottom) })`;
  await page.setViewportSize({ width: 1280, height: 800 });
  await withWorkerScript(async (serveNewVersion) => {
    await page.goto('/admin/login');
    await activeScope(page);
    const before = await page.evaluate<{ scrollHeight: number; innerHeight: number; frameBottom: number }>(pageSize);
    expect(before.scrollHeight, 'the sign-in page fits the window before the banner').toBe(before.innerHeight);

    serveNewVersion();
    await checkForUpdate(page);
    await expect(banner).toBeVisible({ timeout: 30_000 });
  });

  const box = await banner.boundingBox();
  expect(box?.height ?? 0).toBeGreaterThan(0);
  const after = await page.evaluate<{ scrollHeight: number; innerHeight: number; frameBottom: number }>(pageSize);
  expect(after.scrollHeight, 'the banner adds no vertical scroll').toBe(after.innerHeight);
  expect(after.frameBottom, 'the sign-in frame still reaches the bottom of the window').toBe(after.innerHeight);
});

/** The four staff app tags, each exactly once (`1`) or all gone (`0`). */
async function expectStaffTags(page: Page, count: 0 | 1): Promise<void> {
  await expect(page.locator('link[rel="manifest"][href="/manifest.webmanifest"]')).toHaveCount(count);
  await expect(page.locator('meta[name="theme-color"][content="#572e2b"]')).toHaveCount(count);
  await expect(page.locator('link[rel="apple-touch-icon"][href="/pwa/apple-touch-icon-180.png"]')).toHaveCount(count);
  await expect(page.locator('meta[name="apple-mobile-web-app-title"][content="CSPS Admin"]')).toHaveCount(count);
}

test('@pwa a direct load keeps the server tags once, and the move back to a public page removes them (14 D-105)', async ({
  page,
  guard,
}) => {
  // Both loads of the sign-in page ask the refresh cookie for a session first; with none that answer is a 401.
  guard.expectStatus('/api/v1/auth/refresh', 401);
  await page.goto('/admin/login');
  await expect(page.getByRole('button', { name: 'Sign In' })).toBeVisible();
  // The server wrote the four tags into this page; the layout adds no second copy.
  await expectStaffTags(page, 1);

  // A client-side move back to the public site removes the server's tags too.
  await page.evaluate(`window.cspsSameDocument = true`);
  await page.getByRole('link', { name: 'Back to the CSPS website' }).click();
  await expect(page).toHaveURL(/\/$/);
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  expect(await page.evaluate(`window.cspsSameDocument === true`), 'the move back was client-side').toBe(true);
  await expectStaffTags(page, 0);

  // The next staff layout adds them back, once.
  await page.getByRole('link', { name: 'Staff Login' }).click();
  await expect(page.getByRole('button', { name: 'Sign In' })).toBeVisible();
  expect(await page.evaluate(`window.cspsSameDocument === true`), 'the move in was client-side').toBe(true);
  await expectStaffTags(page, 1);
});

// W3 the offline screen (14 D-15, D-29, D-32, D-33; plan 14-24). With no signal, the worker's app shell opens and the
// offline screen shows in place of the asked page, with the address unchanged and no update banner.

const OFFLINE_HEADING = { level: 1, name: "You're offline" } as const;

/** The offline screen is up at `path`: title, focused h1, one h1, no banner, no axe finding. */
async function expectOfflineScreen(page: Page, path: string): Promise<void> {
  const heading = page.getByRole('heading', OFFLINE_HEADING);
  await expect(heading).toBeVisible();
  expect(new URL(page.url()).pathname).toBe(path);
  await expect(heading).toBeFocused();
  await expect(page).toHaveTitle("You're offline · CSPS Admin");
  await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
  await expect(page.getByRole('button', { name: 'Try Again' })).toBeVisible();
  await expect(page.locator('[data-ui="update-banner"]')).toHaveCount(0);
  await expectNoAxeViolations(page);
}

/** Runs `work` with the browser context offline, and puts the signal back whatever happens. */
async function withNoSignal(page: Page, work: () => Promise<void>): Promise<void> {
  // Let the page's photo downloads finish first, so cutting the signal does not fail them (14 D-165).
  await page.waitForLoadState('networkidle');
  await page.context().setOffline(true);
  try {
    await work();
  } finally {
    await page.context().setOffline(false);
  }
  // The page sees the signal a moment after the context does (WR-04).
  await page.waitForFunction('navigator.onLine');
}

test('@pwa reloading /admin/orders with no signal shows the offline screen from the app shell', async ({
  page,
  request,
  guard,
}) => {
  await signInFreshStaff(page, request, guard);
  await activeScope(page);
  await page.goto('/admin/orders');
  await expect(page.getByRole('navigation', { name: 'Admin' })).toBeVisible();

  await withNoSignal(page, async () => {
    await page.reload();
    await expectOfflineScreen(page, '/admin/orders');
    await expect(page.getByRole('navigation', { name: 'Admin' })).toHaveCount(0);
  });
});

test('@pwa opening /admin/login with no signal shows the offline screen, not the sign-in form', async ({
  page,
  guard,
}) => {
  // The first open asks the refresh cookie for a session; with none that answer is a 401.
  guard.expectStatus('/api/v1/auth/refresh', 401);
  await page.goto('/admin/login');
  await expect(page.getByRole('button', { name: 'Sign In' })).toBeVisible();
  await activeScope(page);

  await withNoSignal(page, async () => {
    await page.reload();
    await expectOfflineScreen(page, '/admin/login');
    await expect(page.getByRole('button', { name: 'Sign In' })).toHaveCount(0);
  });
});

test('@pwa a session check that gets no answer at all shows the offline screen', async ({ page, guard }) => {
  guard.expectFailure('/api/v1/auth/refresh');
  await page.route('**/api/v1/auth/refresh', (route) => route.abort('internetdisconnected'));

  await page.goto('/admin/orders');

  await expectOfflineScreen(page, '/admin/orders');
});

test('@pwa a 503 answer to the session check at boot shows the admin error screen, not the offline screen', async ({
  page,
  guard,
}) => {
  guard.expectStatus('/api/v1/auth/refresh', 503);
  await page.route('**/api/v1/auth/refresh', (route) =>
    route.fulfill({
      status: 503,
      contentType: 'application/problem+json',
      body: JSON.stringify({ title: 'Service unavailable', status: 503 }),
    }),
  );

  await page.goto('/admin/orders');

  await expect(page.getByText('Something went wrong')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Reload Page' })).toBeVisible();
  await expect(page.getByRole('heading', OFFLINE_HEADING)).toHaveCount(0);
});

const STILL_OFFLINE = 'Still no signal. Check your mobile data or Wi-Fi, then try again.';

/** Presses Try Again with no signal: the button keeps focus and the status line says there is still no signal. */
async function tryAgainStillOffline(page: Page): Promise<void> {
  const tryAgain = page.getByRole('button', { name: 'Try Again' });
  await tryAgain.click();
  await expect(page.locator('main#main').getByRole('status')).toHaveText(STILL_OFFLINE);
  await expect(tryAgain).toBeFocused();
  await expect(page.getByRole('heading', OFFLINE_HEADING)).toBeVisible();
}

test('@pwa Try Again with no signal says so; with the signal back it opens the sign-in page', async ({
  page,
  guard,
}) => {
  // Each open of the sign-in page with a signal asks the refresh cookie for a session; with none that answer is a 401.
  // Try Again asks the server even with no signal (WR-02), so that request fails.
  guard.expectStatus('/api/v1/auth/refresh', 401);
  guard.expectFailure('/api/v1/auth/refresh');
  await page.goto('/admin/login');
  await expect(page.getByRole('button', { name: 'Sign In' })).toBeVisible();
  await activeScope(page);

  await withNoSignal(page, async () => {
    await page.reload();
    await expectOfflineScreen(page, '/admin/login');
    await tryAgainStillOffline(page);
    await expectNoAxeViolations(page);
  });

  await page.getByRole('button', { name: 'Try Again' }).click();
  await expect(page.getByRole('button', { name: 'Sign In' })).toBeVisible();
  await expect(page.getByRole('heading', OFFLINE_HEADING)).toHaveCount(0);
  expect(new URL(page.url()).pathname).toBe('/admin/login');
});

test('@pwa with the signal back, Try Again opens the asked page with the live session', async ({
  page,
  request,
  guard,
}) => {
  // Try Again asks the server even with no signal (WR-02), so that request fails.
  guard.expectFailure('/api/v1/auth/refresh');
  await signInFreshStaff(page, request, guard);
  await activeScope(page);
  await page.goto('/admin/orders');
  await expect(page.getByRole('navigation', { name: 'Admin' })).toBeVisible();

  await withNoSignal(page, async () => {
    await page.reload();
    await expectOfflineScreen(page, '/admin/orders');
    await tryAgainStillOffline(page);
  });

  await page.getByRole('button', { name: 'Try Again' }).click();
  await expect(page.getByRole('navigation', { name: 'Admin' })).toBeVisible();
  await expect(page.getByRole('heading', OFFLINE_HEADING)).toHaveCount(0);
  expect(new URL(page.url()).pathname).toBe('/admin/orders');
});

// The layout sweep (UI-SPEC W3 long text and overflow, A11Y): each new screen at five widths, with no sideways scroll,
// one h1 and no axe finding.
const SWEEP_WIDTHS = [320, 390, 820, 1440, 1920] as const;

interface CardFit {
  readonly fits: boolean;
  readonly buttonFillsCard: boolean;
  /** Set only when the screen's h1 or Try Again is not in `main#main`. */
  readonly missing?: string;
}

/**
 * Whether the card's heading, subline and status line stay inside the card, and Try Again takes the card's full width.
 * The card is the smallest element holding both the h1 and Try Again, so a wrapper in the frame does not matter (IN-04).
 */
const OFFLINE_CARD_FIT = `(() => {
  const main = document.querySelector('main#main');
  const named = (selector, text) => [...(main?.querySelectorAll(selector) ?? [])].find((el) => el.textContent.trim() === text);
  const heading = named('h1', "You're offline");
  const button = named('button', 'Try Again');
  if (!heading || !button) {
    return { fits: false, buttonFillsCard: false, missing: heading ? 'Try Again in main#main' : 'the h1 in main#main' };
  }
  let card = heading.parentElement;
  while (!card.contains(button)) {
    card = card.parentElement;
  }
  const box = card.getBoundingClientRect();
  const inside = [...card.querySelectorAll('h1, p')].every((part) => {
    const rect = part.getBoundingClientRect();
    return rect.left >= box.left - 0.5 && rect.right <= box.right + 0.5 && part.scrollWidth <= part.clientWidth;
  });
  return { fits: inside, buttonFillsCard: Math.abs(button.getBoundingClientRect().width - box.width) < 1 };
})()`;

test('@pwa the offline screen at 320 to 1920 px scrolls nothing sideways, keeps one h1 and has no axe finding', async ({
  page,
  guard,
}) => {
  test.setTimeout(Math.max(test.info().timeout, 120_000));
  guard.expectFailure('/api/v1/auth/refresh');
  await page.route('**/api/v1/auth/refresh', (route) => route.abort('internetdisconnected'));
  await page.setViewportSize({ width: 320, height: 800 });
  await page.goto('/admin/orders');
  await expectOfflineScreen(page, '/admin/orders');
  expect(await page.evaluate<CardFit>(OFFLINE_CARD_FIT)).toEqual({ fits: true, buttonFillsCard: true });

  // The longest state: after a failed retry, with the status line shown.
  await tryAgainStillOffline(page);
  for (const width of SWEEP_WIDTHS) {
    await page.setViewportSize({ width, height: 900 });
    expect(await page.evaluate(NO_SIDEWAYS_SCROLL), `sideways scroll at ${String(width)} px`).toBe(true);
    expect(await page.evaluate<CardFit>(OFFLINE_CARD_FIT), `the card at ${String(width)} px`).toEqual({
      fits: true,
      buttonFillsCard: true,
    });
    await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
    await expectNoAxeViolations(page);
  }
});

test('@pwa the update banner at 320 to 1920 px scrolls nothing sideways, keeps one h1 and has no axe finding', async ({
  page,
  request,
  guard,
}) => {
  const banner = page.getByRole('region', BANNER);
  await withWorkerScript(async (serveNewVersion) => {
    await signInFreshStaff(page, request, guard);
    await activeScope(page);
    await page.goto('/admin/orders');
    await expect(page.getByRole('navigation', { name: 'Admin' })).toBeVisible();
    serveNewVersion();
    await checkForUpdate(page);
    await expect(banner).toBeVisible({ timeout: 30_000 });
  });

  for (const width of SWEEP_WIDTHS) {
    await page.setViewportSize({ width, height: 900 });
    await expect(banner).toBeVisible();
    expect(await page.evaluate(NO_SIDEWAYS_SCROLL), `sideways scroll at ${String(width)} px`).toBe(true);
    await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
    await expectNoAxeViolations(page);
  }
});
