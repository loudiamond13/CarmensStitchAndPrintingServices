// The staff worker in a real browser (PERF-06; 14 D-12, D-13, D-33, D-41, plan 14-22), Chromium only. The worker is
// registered by the admin layouts and nothing else: it controls /admin and the pages under it, keeps no /api answer and
// no signed-in page on the device, and a public page neither registers it nor keeps the staff app's head tags. The other
// specs may run with the worker blocked (see playwright.config.ts); this one always lets it run.
import { randomUUID } from 'node:crypto';
import type { Page } from '@playwright/test';
import { signInFreshStaff } from './auth.ts';
import { expect, test } from './fixtures.ts';
import { manilaDate } from './helpers.ts';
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
