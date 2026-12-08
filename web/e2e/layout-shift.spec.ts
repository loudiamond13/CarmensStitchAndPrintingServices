// Layout shift guard (R-33, 14 D-81, D-121, D-122, PERF-07). Lighthouse named the block right under the page head as the
// layout-shift source on /products and /contact, with "Web font loaded" as the cause: the h1 is drawn in the fallback face
// first and the block moved when Barlow Condensed arrived. Each case:
//   - checks that the page's "Barlow Condensed Fallback" face does not list Arial Narrow. The shift came from that source,
//     and this check fails in every engine on every machine.
//   - checks that the page has one "Barlow Condensed Roboto Fallback" face listing local("Roboto"), and that the h1's
//     font stack puts it right after the Arial face (14 D-122). This also fails in every engine on every machine.
//   - holds every font file until the page has drawn with the fallback faces, records where that block starts, lets the
//     fonts load and checks the block did not move. The fallback is only drawn too narrow where Arial Narrow is installed
//     (a Windows PC with Office), so only there can this part see the old shift; the ubuntu CI runner and phones cannot.
//   - on Chromium, the one engine that reports layout-shift entries, also checks that no entry names that block.
// The "with only the Roboto stand-in" cases run the same hold and measure check with the Roboto face alone, as on a phone
// with no Arial. They need a machine with its own Roboto; elsewhere they skip, and device check D.5 covers Android.
import type { Page } from '@playwright/test';
import { expect, expectNoAxeViolations, test } from './fixtures.ts';
import { withSiteContentLock } from './site-content-lock.ts';
import { settle } from './sweep.ts';
import { seedDemoSiteContent } from './testing-api.ts';

// Each test waits its turn for the site content lock, so the 30 second default is not enough (see the site content specs).
test.describe.configure({ timeout: 480_000 });

/** The block Lighthouse names: the first element after the page head. */
const SHIFTED = 'main#main > section:first-child + *';

const ARIAL_FACE = 'Barlow Condensed Fallback';
const ROBOTO_FACE = 'Barlow Condensed Roboto Fallback';
const NO_LOCAL_ROBOTO = 'no local Roboto on this machine; device check D.5 covers Android (14 D-122)';

const OBSERVE_SHIFTS = `
  window.__cspsShiftNodes = [];
  window.__cspsShiftSupported = PerformanceObserver.supportedEntryTypes.includes('layout-shift');
  if (window.__cspsShiftSupported) {
    new PerformanceObserver((list) => {
      for (const entry of list.getEntries()) {
        for (const source of entry.sources || []) {
          window.__cspsShiftNodes.push(source.node);
        }
      }
    }).observe({ type: 'layout-shift', buffered: true });
  }
`;

const SHIFTED_TOP = `document.querySelector('${SHIFTED}').getBoundingClientRect().top`;
const SHIFTED_IS_SOURCE = `window.__cspsShiftNodes.includes(document.querySelector('${SHIFTED}'))`;
// WebKit's document.fonts.check() is true for a face that has not loaded, so the faces' own status is read.
const DISPLAY_FONT_LOADED = `[...document.fonts].some((face) => face.family.replaceAll('"', '') === 'Barlow Condensed' && face.status === 'loaded')`;
// The h1's computed font stack, one family per entry, without quotes.
const H1_FAMILIES = `getComputedStyle(document.querySelector('h1')).fontFamily.split(',').map((family) => family.replaceAll('"', '').trim())`;
// Loads the page's own Roboto face. A machine with no local Roboto rejects the load, which is caught here.
const LOAD_ROBOTO_FACE = `(() => {
  const face = [...document.fonts].find((item) => item.family.replaceAll('"', '') === '${ROBOTO_FACE}');
  return face ? face.load().then(() => true, () => false) : false;
})()`;

/** The src text of every @font-face rule for one family in the page's stylesheets, including rules inside @layer or @media. */
const faceSources = (family: string): string => `(() => {
  const sources = [];
  const walk = (rules) => {
    for (const rule of rules) {
      if (rule instanceof CSSFontFaceRule && rule.style.getPropertyValue('font-family').replaceAll('"', '').trim() === '${family}') {
        sources.push(rule.style.getPropertyValue('src'));
      } else if ('cssRules' in rule) {
        walk(rule.cssRules);
      }
    }
  };
  for (const sheet of document.styleSheets) {
    walk(sheet.cssRules);
  }
  return sources;
})()`;

interface ShiftPage {
  readonly path: string;
  readonly h1: string;
  /** The part of the page that arrives after the first paint, so the first measurement sees the whole head. */
  readonly ready: (page: Page) => Promise<void>;
}

const PAGES: readonly ShiftPage[] = [
  {
    path: '/products',
    h1: 'Every kit, your way.',
    ready: async (page) => {
      await expect(page.getByRole('article')).toHaveCount(6);
    },
  },
  {
    path: '/contact',
    h1: "Let's build your kit.",
    ready: async (page) => {
      await expect(page.getByRole('heading', { level: 2, name: 'Inquiry form' })).toBeVisible();
    },
  },
];

/** A hold on every font file, and the function that lets them load. */
function holdFonts(): { readonly held: Promise<void>; readonly release: () => void } {
  let release: () => void = () => undefined;
  const held = new Promise<void>((resolve) => {
    release = resolve;
  });
  return { held, release };
}

/** Opens the page with every font file held until `fontsHeld` resolves. */
async function openWithFontsHeld(
  page: Page,
  shiftPage: ShiftPage,
  width: number,
  fontsHeld: Promise<void>,
): Promise<void> {
  await page.setViewportSize({ width, height: 900 });
  await page.addInitScript({ content: OBSERVE_SHIFTS });
  await page.route('**/*.woff2', async (route) => {
    await fontsHeld;
    await route.continue();
  });
  // The preloaded font holds the load event, so the page is opened without waiting for it.
  await page.goto(shiftPage.path, { waitUntil: 'commit' });
  await expect(page.locator('h1')).toHaveText(shiftPage.h1);
  await shiftPage.ready(page);
  await settle(page);
}

/** Records the block's top with the fonts held, lets them load and checks the block moved 1 px or less. */
async function expectBlockStaysPut(page: Page, release: () => void): Promise<void> {
  expect(await page.evaluate<boolean>(DISPLAY_FONT_LOADED), 'the display font is still held').toBe(false);
  const fallbackTop = await page.evaluate<number>(SHIFTED_TOP);

  release();
  await page.evaluate('document.fonts.ready.then(() => true)');
  await page.waitForLoadState('networkidle');
  // networkidle does not mean the font has been decoded, so the loaded state is polled.
  await expect
    .poll(() => page.evaluate<boolean>(DISPLAY_FONT_LOADED), { message: 'the display font has loaded' })
    .toBe(true);
  await settle(page);
  const fontTop = await page.evaluate<number>(SHIFTED_TOP);

  expect(
    Math.abs(fontTop - fallbackTop),
    `block top: ${String(fallbackTop)} px before the font, ${String(fontTop)} px after`,
  ).toBeLessThanOrEqual(1);
  if (await page.evaluate<boolean>('window.__cspsShiftSupported')) {
    expect(await page.evaluate<boolean>(SHIFTED_IS_SOURCE), 'a layout-shift entry names the block').toBe(false);
  }
  await expectNoAxeViolations(page);
}

for (const shiftPage of PAGES) {
  for (const width of [390, 1440] as const) {
    test(`@layout-shift ${shiftPage.path} at ${String(width)} px: the block under the page head stays put when the fonts load`, async ({
      page,
      request,
    }) => {
      await withSiteContentLock(async () => {
        await seedDemoSiteContent(request);
        const fonts = holdFonts();
        try {
          await openWithFontsHeld(page, shiftPage, width, fonts.held);
          const fallbackSources = await page.evaluate<string[]>(faceSources(ARIAL_FACE));
          expect(fallbackSources, `the page has one "${ARIAL_FACE}" face`).toHaveLength(1);
          expect(fallbackSources[0], 'the Barlow fallback face lists no Arial Narrow (D-121)').not.toMatch(
            /arial narrow/i,
          );
          const robotoSources = await page.evaluate<string[]>(faceSources(ROBOTO_FACE));
          expect(robotoSources, `the page has one "${ROBOTO_FACE}" face (14 D-122)`).toHaveLength(1);
          expect(robotoSources[0], 'the Roboto face lists local("Roboto")').toMatch(/local\("?Roboto"?\)/);
          expect(
            (await page.evaluate<string[]>(H1_FAMILIES)).slice(0, 3),
            'the h1 stack puts the Roboto face right after the Arial face',
          ).toEqual(['Barlow Condensed', ARIAL_FACE, ROBOTO_FACE]);
          await expectBlockStaysPut(page, fonts.release);
        } finally {
          fonts.release();
        }
      });
    });

    test(`@layout-shift ${shiftPage.path} at ${String(width)} px with only the Roboto stand-in: the block under the page head stays put when the fonts load`, async ({
      page,
      request,
    }) => {
      await withSiteContentLock(async () => {
        await seedDemoSiteContent(request);
        const fonts = holdFonts();
        try {
          await openWithFontsHeld(page, shiftPage, width, fonts.held);
          test.skip(!(await page.evaluate<boolean>(LOAD_ROBOTO_FACE)), NO_LOCAL_ROBOTO);
          // The stack of a phone with no Arial.
          await page.evaluate(
            `document.documentElement.style.setProperty('--font-display', '"Barlow Condensed", "${ROBOTO_FACE}", sans-serif')`,
          );
          await settle(page);
          expect((await page.evaluate<string[]>(H1_FAMILIES)).slice(0, 2)).toEqual(['Barlow Condensed', ROBOTO_FACE]);
          // Only shifts from the font swap count, not the switch to the Roboto stack above.
          await page.evaluate('window.__cspsShiftNodes = []');
          await expectBlockStaysPut(page, fonts.release);
        } finally {
          fonts.release();
        }
      });
    });
  }
}
