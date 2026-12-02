// Layout shift guard (R-33, 14 D-81, D-121, PERF-07). Lighthouse named the block right under the page head as the
// layout-shift source on /products and /contact, with "Web font loaded" as the cause: the h1 is drawn in the fallback face
// first and the block moved when Barlow Condensed arrived. Each case:
//   - checks that the page's "Barlow Condensed Fallback" face does not list Arial Narrow. The shift came from that source,
//     and this check fails in every engine on every machine.
//   - holds every font file until the page has drawn with the fallback faces, records where that block starts, lets the
//     fonts load and checks the block did not move. The fallback is only drawn too narrow where Arial Narrow is installed
//     (a Windows PC with Office), so only there can this part see the old shift; the ubuntu CI runner and phones cannot.
//   - on Chromium, the one engine that reports layout-shift entries, also checks that no entry names that block.
import type { Page } from '@playwright/test';
import { expect, expectNoAxeViolations, test } from './fixtures.ts';
import { withSiteContentLock } from './site-content-lock.ts';
import { settle } from './sweep.ts';
import { seedDemoSiteContent } from './testing-api.ts';

// Each test waits its turn for the site content lock, so the 30 second default is not enough (see the site content specs).
test.describe.configure({ timeout: 480_000 });

/** The block Lighthouse names: the first element after the page head. */
const SHIFTED = 'main#main > section:first-child + *';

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

// The src text of every "Barlow Condensed Fallback" @font-face rule in the page's stylesheets, including rules inside
// @layer or @media blocks.
const FALLBACK_FACE_SOURCES = `(() => {
  const sources = [];
  const walk = (rules) => {
    for (const rule of rules) {
      if (rule instanceof CSSFontFaceRule && rule.style.getPropertyValue('font-family').replaceAll('"', '').trim() === 'Barlow Condensed Fallback') {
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

for (const shiftPage of PAGES) {
  for (const width of [390, 1440] as const) {
    test(`@layout-shift ${shiftPage.path} at ${String(width)} px: the block under the page head stays put when the fonts load`, async ({
      page,
      request,
    }) => {
      await withSiteContentLock(async () => {
        await seedDemoSiteContent(request);
        await page.setViewportSize({ width, height: 900 });
        await page.addInitScript({ content: OBSERVE_SHIFTS });
        let release: () => void = () => undefined;
        const fontsHeld = new Promise<void>((resolve) => {
          release = resolve;
        });
        await page.route('**/*.woff2', async (route) => {
          await fontsHeld;
          await route.continue();
        });
        try {
          // The preloaded font holds the load event, so the page is opened without waiting for it.
          await page.goto(shiftPage.path, { waitUntil: 'commit' });
          await expect(page.locator('h1')).toHaveText(shiftPage.h1);
          await shiftPage.ready(page);
          await settle(page);
          const fallbackSources = await page.evaluate<string[]>(FALLBACK_FACE_SOURCES);
          expect(fallbackSources, 'the page has one "Barlow Condensed Fallback" face').toHaveLength(1);
          expect(fallbackSources[0], 'the Barlow fallback face lists no Arial Narrow (D-121)').not.toMatch(
            /arial narrow/i,
          );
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
        } finally {
          release();
        }
      });
    });
  }
}
