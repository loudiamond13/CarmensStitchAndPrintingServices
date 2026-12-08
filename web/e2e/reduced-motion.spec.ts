// Reduced motion in the browser (PERF-07, UI-SPEC W4, 14 D-30, D-48): with the device asking for less motion, nothing moves
// except the button's slow pending spinner (D-30). The spinner is the only animation the page may still run.
//   - opening and closing a dialog, the slide-over and a toast on the Component Showcase leave no running animation;
//   - the same for the admin drawer and the public site menu on a phone-wide page;
//   - the two media spinners (the gallery and the order photos) stay still, and a pending button's spinner turns once in 2.4 s;
//   - a click on a navigation link starts no View Transition.
// Each sample is taken inside one page task, 40 ms after the click, so an animation that was wrongly left on is still running.
// The e2e TypeScript program has no DOM types, so page code is a string or a function over a small typed `globalThis`;
// values reach it as an argument, never spliced in. The probe class string below is the one both media spinners use
// (motion-inventory.node.test.ts pins it in their recipes).
import type { Page } from '@playwright/test';
import { dashboardHeading, signInFreshStaff } from './auth.ts';
import { expect, test } from './fixtures.ts';

test.use({ reducedMotion: 'reduce' });

/** Long enough for any animation that was left on to be running, shorter than the 150 ms exit animations. */
const SAMPLE_MS = 40;

const PHONE = { width: 390, height: 844 } as const;

interface Click {
  /** A selector for the element to look inside, or '' for the whole page. */
  readonly within: string;
  /** The visible text of the button, or '' to find it by aria-label. */
  readonly text: string;
  readonly label: string;
  /** A key to press on the window instead of clicking a button (Esc closes the drawer, as in motion.spec.ts). */
  readonly key?: string;
}

interface PageButton {
  readonly textContent: string | null;
  getAttribute(name: string): string | null;
  click(): void;
}

interface PageRoot {
  querySelectorAll(selector: string): Iterable<PageButton>;
}

interface PageAnimation {
  readonly playState: string;
  readonly animationName?: string;
  readonly transitionProperty?: string;
  readonly effect: {
    readonly target: {
      readonly tagName: string;
      getAttribute(name: string): string | null;
      closest(selector: string): unknown;
    };
    getComputedTiming(): { readonly duration: unknown };
  };
}

interface PageScope {
  readonly KeyboardEvent: new (type: string, init: { key: string; bubbles: boolean; cancelable: boolean }) => unknown;
  dispatchEvent(event: unknown): boolean;
  readonly document: PageRoot & { querySelector(selector: string): PageRoot | null; getAnimations(): PageAnimation[] };
}

/**
 * A page function (sent to the browser as source, so it is self-contained): clicks one button (or presses a key) and lists the running
 * animations 40 ms later, as "name on tag.class". The pending button spinner (D-30) is left out of the list.
 */
function clickAndSampleInPage({ within, text, label, key, delay }: Click & { delay: number }): Promise<string[]> {
  const scope = globalThis as unknown as PageScope;
  return new Promise((resolve, reject) => {
    if (key !== undefined) {
      scope.dispatchEvent(new scope.KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
    }
    const root = within === '' ? scope.document : scope.document.querySelector(within);
    const button =
      root === null
        ? undefined
        : [...root.querySelectorAll('button')].find(
            (candidate) =>
              (text !== '' && candidate.textContent?.trim() === text) ||
              (label !== '' && candidate.getAttribute('aria-label') === label),
          );
    if (key === undefined && button === undefined) {
      reject(new Error(`No button to click: ${within} ${text} ${label}`));
      return;
    }
    button?.click();
    setTimeout(() => {
      resolve(
        scope.document
          .getAnimations()
          .filter((animation) => animation.playState === 'running')
          .filter(
            (animation) =>
              !(
                animation.animationName === 'csp-spin' &&
                animation.effect.target.closest('button') !== null &&
                animation.effect.getComputedTiming().duration === 2400
              ),
          )
          .map(
            (animation) =>
              `${animation.animationName ?? animation.transitionProperty ?? 'animation'} on ${animation.effect.target.tagName.toLowerCase()}.${(animation.effect.target.getAttribute('class') ?? '').slice(0, 60)}`,
          ),
      );
    }, delay);
  });
}

/** Clicks one button and lists the running animations (the spinner excepted) 40 ms later, inside one page task. */
function clickAndSample(page: Page, click: Click): Promise<string[]> {
  return page.evaluate(clickAndSampleInPage, { ...click, delay: SAMPLE_MS });
}

/** The device really asks for reduced motion, so the cases below are not passing on a page that ignores it. */
async function expectReducedMotionOn(page: Page): Promise<void> {
  expect(await page.evaluate<boolean>("matchMedia('(prefers-reduced-motion: reduce)').matches")).toBe(true);
}

async function openShowcase(page: Page): Promise<void> {
  test.setTimeout(120_000);
  const response = await page.goto('/dev/components');
  expect(response?.status()).toBe(200);
  // The showcase draws about 250 cases in one commit, which WebKit takes 6 to 10 s to show, longer than the 5 s default.
  await expect(page.locator('h1')).toHaveText('Component Showcase', { timeout: 30_000 });
  await expectReducedMotionOn(page);
}

const SURFACES = [
  { name: 'dialog', trigger: 'Open Add Payment', title: 'Add Payment' },
  { name: 'slide-over', trigger: 'Open Add User', title: 'Add User' },
] as const;

for (const { name, trigger, title } of SURFACES) {
  test(`@reduced-motion ${name}: ${title} opens and closes with nothing running`, async ({ page }) => {
    await openShowcase(page);

    const opening = await clickAndSample(page, { within: '', text: trigger, label: '' });
    expect(opening, 'running while it opens').toEqual([]);
    await expect(page.getByRole('dialog', { name: title })).toBeVisible();

    const closing = await clickAndSample(page, { within: '[role="dialog"]', text: 'Cancel', label: '' });
    expect(closing, 'running while it closes').toEqual([]);
    await expect(page.getByRole('dialog', { name: title })).toHaveCount(0);
  });
}

test('@reduced-motion toast: a toast appears and is dismissed with nothing running', async ({ page }) => {
  await openShowcase(page);

  const appearing = await clickAndSample(page, { within: '', text: 'Show danger toast', label: '' });
  expect(appearing, 'running while it appears').toEqual([]);
  const layer = page.locator('[data-ui="s-toast-layer"]');
  await expect(layer).toContainText("Couldn't save order");

  const leaving = await clickAndSample(page, { within: '[data-ui="s-toast-layer"]', text: '', label: 'Dismiss' });
  expect(leaving, 'running while it leaves').toEqual([]);
  await expect(layer).not.toContainText("Couldn't save order");
});

test('@reduced-motion spinners: the media spinners stand still and a pending button turns once in 2.4 s (14 D-30)', async ({
  page,
}) => {
  await openShowcase(page);

  const spinners = await page.evaluate<{ inButton: boolean; name: string; seconds: number }[]>(
    `[...document.querySelectorAll('.animate-csp-spin')].map((spinner) => ({
      inButton: spinner.closest('button') !== null,
      name: getComputedStyle(spinner).animationName,
      seconds: parseFloat(getComputedStyle(spinner).animationDuration),
    }))`,
  );

  expect(
    spinners.some((spinner) => spinner.inButton),
    'the showcase shows a pending button',
  ).toBe(true);
  for (const spinner of spinners) {
    expect(spinner).toEqual({ inButton: true, name: 'csp-spin', seconds: 2.4 });
  }

  // The two media spinners (media.recipe.ts and orderPhotos.recipe.ts) show only while a photo loads, so a probe takes their class string.
  const probe = await page.evaluate<string>(`(() => {
    const element = document.createElement('div');
    element.className = 'animate-csp-spin motion-reduce:animate-none';
    document.body.append(element);
    const name = getComputedStyle(element).animationName;
    element.remove();
    return name;
  })()`);
  expect(probe, 'a media spinner stands still').toBe('none');
});

test('@reduced-motion admin drawer: the phone navigation drawer opens and closes with nothing running', async ({
  page,
  request,
  guard,
}) => {
  test.setTimeout(120_000);
  const user = await signInFreshStaff(page, request, guard);
  await page.setViewportSize(PHONE);
  await expect(page.locator('h1')).toHaveText(dashboardHeading(user));
  await expectReducedMotionOn(page);

  const opening = await clickAndSample(page, { within: '', text: '', label: 'Open navigation' });
  expect(opening, 'running while it opens').toEqual([]);
  await expect(page.getByRole('dialog', { name: 'Navigation' })).toBeVisible();

  const closing = await clickAndSample(page, { within: '', text: '', label: '', key: 'Escape' });
  expect(closing, 'running while it closes').toEqual([]);
  await expect(page.getByRole('dialog', { name: 'Navigation' })).toHaveCount(0);
});

test('@reduced-motion site menu: the public phone menu opens and closes with nothing running', async ({ page }) => {
  await page.setViewportSize(PHONE);
  const response = await page.goto('/');
  expect(response?.status()).toBe(200);
  await expect(page.locator('h1')).toBeVisible();
  await expectReducedMotionOn(page);

  const opening = await clickAndSample(page, { within: '', text: '', label: 'Menu' });
  expect(opening, 'running while it opens').toEqual([]);
  await expect(page.getByRole('navigation', { name: 'Mobile' })).toBeVisible();

  const closing = await clickAndSample(page, { within: '', text: '', label: 'Menu' });
  expect(closing, 'running while it closes').toEqual([]);
  await expect(page.getByRole('navigation', { name: 'Mobile' })).toBeHidden();
});

// Counts the page changes that start a View Transition. An engine without the API has no wrapper and counts 0.
const COUNT_VIEW_TRANSITIONS = `
  window.__cspsViewTransitions = 0;
  if (typeof document.startViewTransition === 'function') {
    const original = document.startViewTransition.bind(document);
    document.startViewTransition = (...args) => {
      window.__cspsViewTransitions += 1;
      return original(...args);
    };
  }
`;

test('@reduced-motion page change: a click on a navigation link starts no View Transition', async ({ page }) => {
  await page.addInitScript(COUNT_VIEW_TRANSITIONS);
  await page.setViewportSize({ width: 1440, height: 900 });
  const response = await page.goto('/');
  expect(response?.status()).toBe(200);
  await expect(page.locator('h1')).toBeVisible();
  await expectReducedMotionOn(page);

  await page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Products', exact: true }).click();

  await expect(page).toHaveURL(/\/products$/);
  await expect(page.locator('h1')).toBeVisible();
  expect(await page.evaluate<number>('window.__cspsViewTransitions')).toBe(0);
});

test('@reduced-motion admin page change: a click on a sidebar link starts no View Transition', async ({
  page,
  request,
  guard,
}) => {
  test.setTimeout(120_000);
  await page.addInitScript(COUNT_VIEW_TRANSITIONS);
  const user = await signInFreshStaff(page, request, guard);
  await page.setViewportSize({ width: 1440, height: 900 });
  await expect(page.locator('h1')).toHaveText(dashboardHeading(user));
  await expectReducedMotionOn(page);
  await page.evaluate('(window.__cspsViewTransitions = 0)');

  await page.locator('[data-ui="s-admin-side"]').getByRole('link', { name: 'Orders', exact: true }).click();

  await expect(page).toHaveURL(/\/admin\/orders$/);
  await expect(page.locator('h1')).toBeVisible();
  expect(await page.evaluate<number>('window.__cspsViewTransitions')).toBe(0);
});
