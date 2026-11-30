// The owner's WCAG rulings, checked on computed styles in the real browser (A11Y-04, UI-SPEC Color → owner-ruled rows,
// D-31; plan 02-35), on every Phase 2 page (sweep.ts) in both admin themes and in all five projects:
//   - D-02: no text-bearing element renders below opacity 1. The only allowed fade is a disabled control's (the
//     `disabled:` / `aria-disabled:opacity-45` allow-list); everything else on the D-02 allow-list carries no text.
//   - D-05: no element computes to opacity 0 or visibility hidden while it has keyboard focus, Tabbing through the whole
//     page; the photo tile's decorative grip is the only thing hidden at rest, only on devices that hover, and it appears
//     on keyboard focus within the tile (touch draws no grip). Make Cover, the move buttons, Edit description and Delete
//     are always shown (Phase 9, D-13 and D-14).
//   - D-03: current and selected items (site link, sidebar item, tab-bar item, selected tab) are weight 700, their
//     inactive siblings 600.
//   - D-BL-02: the current sidebar row hides its "Manager" tag; on other rows it shows at full opacity (FYI-01).
//   - O-3: the current public drawer link is 800 italic with aria-current="page" (the showcase's opened SiteHeader drawer).
//   - O-6: under reduced motion the skeleton shimmer and the modal, slide-over and toast entry animations are none.
// Opacity is read as the effective value (the product of the element's and its ancestors' computed opacity), because a
// faded parent fades its text as much as the text's own opacity would.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures.ts';
import { isShowcase, openPage, PAGES, settle } from './sweep.ts';

const DESKTOP = { width: 1280, height: 900 } as const;
const PHONE = { width: 390, height: 844 } as const;

/** A page-script helper: the element's effective opacity (its own times every ancestor's). */
const EFFECTIVE_OPACITY = `const effectiveOpacity = (element) => {
  let opacity = 1;
  for (let node = element; node; node = node.parentElement) opacity *= parseFloat(getComputedStyle(node).opacity);
  return opacity;
};
const describe = (element) => {
  const kase = element.closest('[data-case]');
  const text = (element.textContent || element.getAttribute('aria-label') || '').trim().replace(/\\s+/g, ' ').slice(0, 40);
  return element.tagName.toLowerCase() + ' "' + text + '"' + (kase ? ' in [data-case=' + kase.getAttribute('data-case') + ']' : '');
};`;

const READ_FADED_TEXT = `(() => {
  ${EFFECTIVE_OPACITY}
  const ownText = (element) => [...element.childNodes].some((node) => node.nodeType === 3 && node.data.trim() !== '');
  return [...document.body.querySelectorAll('*')]
    .filter((element) => ownText(element) && element.getClientRects().length > 0)
    .filter((element) => !element.closest(':disabled, [aria-disabled="true"]'))
    .filter((element) => effectiveOpacity(element) < 1)
    .map((element) => describe(element) + ' opacity ' + effectiveOpacity(element).toFixed(2));
})()`;

for (const pageCase of PAGES) {
  test(`@a11y-rulings D-02 no text-bearing element on ${pageCase.name} renders below opacity 1`, async ({ page }) => {
    test.setTimeout(isShowcase(pageCase) ? 120_000 : 60_000);
    for (const size of [DESKTOP, PHONE]) {
      await page.setViewportSize(size);
      if (size === DESKTOP) {
        await openPage(page, pageCase);
      }
      await settle(page);
      expect(await page.evaluate<string[]>(READ_FADED_TEXT), `${String(size.width)}px`).toEqual([]);
    }
  });
}

/** What has keyboard focus now, and whether it can be seen. */
interface FocusReading {
  readonly key: string | null;
  readonly description: string;
  readonly opacity: number;
  readonly visibility: string;
  /** Where the element sits against the walk's part of the page: inside it, past its end, or before its start (wrapped). */
  readonly place: 'in' | 'after' | 'before';
}

/** A page-script helper: an element's place against the `[data-e2e-part-start]` and `[data-e2e-part-end]` sections, when set. */
const PLACE = `const place = (element) => {
  const start = document.querySelector('[data-e2e-part-start]');
  const end = document.querySelector('[data-e2e-part-end]');
  if (end !== null && (end.contains(element) || end.compareDocumentPosition(element) & Node.DOCUMENT_POSITION_FOLLOWING)) return 'after';
  if (start !== null && !start.contains(element) && start.compareDocumentPosition(element) & Node.DOCUMENT_POSITION_PRECEDING) return 'before';
  return 'in';
};`;

const READ_FOCUS = `(() => {
  ${EFFECTIVE_OPACITY}
  ${PLACE}
  const element = document.activeElement;
  if (!element || element === document.body) return { key: null, description: 'body', opacity: 1, visibility: 'visible', place: 'in' };
  if (!element.hasAttribute('data-e2e-focus')) element.setAttribute('data-e2e-focus', String(document.querySelectorAll('[data-e2e-focus]').length));
  return {
    key: element.getAttribute('data-e2e-focus'),
    description: describe(element),
    opacity: effectiveOpacity(element),
    visibility: getComputedStyle(element).visibility,
    place: place(element),
  };
})()`;

/** The number of elements in the walk's part that Tab can reach at most (a bound for the walk). */
const COUNT_TABBABLE = `(() => {
  ${PLACE}
  return [...document.querySelectorAll('a[href], button, input, select, textarea, [tabindex]')].filter(
    (element) => element.tabIndex >= 0 && !element.disabled && place(element) === 'in',
  ).length;
})()`;

/** Starts the walk: at the top of the page, or on the part's first section (made focusable by script only, never by Tab). */
const START_WALK = `(() => {
  const start = document.querySelector('[data-e2e-part-start]');
  if (start !== null) {
    start.tabIndex = -1;
    start.focus();
  } else if (document.activeElement instanceof HTMLElement) {
    document.activeElement.blur();
  }
  return true;
})()`;

/**
 * How a walk ended: past its part's end, wrapped to before its start, back at a visited element, held on one element for
 * more presses than a date field has parts, or at the press bound.
 */
type WalkEnd = 'after' | 'before' | 'revisit' | 'stuck' | 'bound';

interface Walk {
  readonly stops: number;
  readonly hidden: string[];
  readonly end: WalkEnd;
  /** The key of the walk's last stop. */
  readonly lastStop: string | null;
}

/**
 * The page's last element in document order that Tab can reach (the COUNT_TABBABLE filter, drawn and not hidden; one
 * radio per group), with its walk key, or null key when the walk never focused it. WebKit's Tab skips links.
 */
function lastTabbable(skipLinks: boolean): string {
  return `(() => {
  const candidates = [...document.querySelectorAll('a[href], button, input, select, textarea, [tabindex]')].filter(
    (element) =>
      element.tabIndex >= 0 &&
      !element.disabled &&
      element.getClientRects().length > 0 &&
      getComputedStyle(element).visibility !== 'hidden' &&
      !element.closest('[inert]') &&
      !(${String(skipLinks)} && element.matches('a[href]:not([tabindex])')),
  );
  const tabbable = candidates.filter((element) => {
    if (!(element instanceof HTMLInputElement) || element.type !== 'radio' || element.name === '') return true;
    const group = candidates.filter((other) => other instanceof HTMLInputElement && other.type === 'radio' && other.name === element.name && other.form === element.form);
    const checked = group.find((other) => other.checked);
    return element === (checked ?? group[0]);
  });
  const last = tabbable.at(-1);
  if (last === undefined) return { key: null, description: 'none' };
  const text = (last.textContent || last.getAttribute('aria-label') || '').trim().replace(/\\s+/g, ' ').slice(0, 40);
  return { key: last.getAttribute('data-e2e-focus'), description: last.tagName.toLowerCase() + ' "' + text + '"' };
})()`;
}

/**
 * Whether the last part's walk went round the whole page: it wrapped to before its start after visiting the page's last
 * tabbable element, or it stopped on that element (Firefox keeps focus there). A control that holds Tab anywhere else fails.
 */
async function lastPartWentRound(page: Page, walk: Walk, skipLinks: boolean): Promise<{ ok: boolean; why: string }> {
  const last = await page.evaluate<{ key: string | null; description: string }>(lastTabbable(skipLinks));
  const why = `ended ${walk.end} on stop ${String(walk.lastStop)}; the page's last tabbable element is ${last.description} (stop ${String(last.key)})`;
  const wrapped = walk.end === 'before' && last.key !== null;
  const heldOnLast = walk.end === 'stuck' && last.key !== null && walk.lastStop === last.key;
  return { ok: wrapped || heldOnLast, why };
}

/** Tabs through the page (or one part of it) and returns every stop where the focused element cannot be seen. */
async function tabThrough(page: Page): Promise<Walk> {
  await page.evaluate<boolean>(START_WALK);
  // A native date field takes up to four Tab presses (its month, day and year parts, and its picker button) on one element.
  const bound = (await page.evaluate<number>(COUNT_TABBABLE)) * 4 + 20;
  const hidden: string[] = [];
  const seen = new Set<string>();
  let last: string | null = null;
  let repeats = 0;
  let stops = 0;
  let end: WalkEnd = 'bound';
  for (let press = 0; press < bound; press += 1) {
    await page.keyboard.press('Tab');
    let focus = await page.evaluate<FocusReading>(READ_FOCUS);
    if (focus.opacity < 1 || focus.visibility === 'hidden') {
      // The approved reveal is a 0.15s opacity transition (App. B `.csp-thumb-actions`), so a faded control is read
      // again once it has run: the check is that focus makes the control visible, not that the fade-in takes no time.
      await settle(page);
      focus = await page.evaluate<FocusReading>(READ_FOCUS);
    }
    if (focus.key === null) {
      continue;
    }
    if (focus.place !== 'in') {
      // Past the part's end (the next part checks it) or wrapped to before its start.
      end = focus.place;
      break;
    }
    if (focus.key === last) {
      // Still on the same element: Tab moved between the parts of a native date field (Chromium, Firefox). More presses
      // than a date field has parts means Tab stays put: Firefox keeps focus on the page's last element.
      repeats += 1;
      if (repeats > 4) {
        end = 'stuck';
        break;
      }
      continue;
    }
    repeats = 0;
    last = focus.key;
    if (seen.has(focus.key)) {
      // Back at an element visited before: the walk went round the whole page.
      end = 'revisit';
      break;
    }
    seen.add(focus.key);
    stops += 1;
    if (focus.opacity <= 0 || focus.visibility === 'hidden') {
      hidden.push(`${focus.description} opacity ${focus.opacity.toFixed(2)} visibility ${focus.visibility}`);
    }
  }
  return { stops, hidden, end, lastStop: last };
}

for (const pageCase of PAGES.filter((candidate) => !isShowcase(candidate))) {
  test(`@a11y-rulings D-05 no focused element on ${pageCase.name} computes to opacity 0 or visibility hidden while Tabbing`, async ({
    page,
  }) => {
    test.setTimeout(60_000);
    await page.setViewportSize(DESKTOP);
    await openPage(page, pageCase);

    const { stops, hidden } = await tabThrough(page);
    // WebKit's Tab skips links (Safari's default), so its walk is shorter, but it still reaches every button and field:
    // the public header's burger or "Get a Quote" button at `/`.
    expect(stops).toBeGreaterThan(0);
    expect(hidden).toEqual([]);
  });
}

// The showcase has a few hundred Tab stops, which took 7 to 8 minutes in one walk on iPhone (14 D-70, R-22). The walk is split at
// section starts into parts of about the same number of stops: part 1 starts at the top of the page, each later part on its first
// section, and each part ends where the next begins; the last part ends where Tab wraps to the top. Together they check every stop
// of the one walk. (In Chromium and Firefox the one walk used to end at the first native date field, whose parts read as a revisit.)
const SHOWCASE_PARTS = 8;

/** Marks the part's first section and the next part's first section; returns the section count and the start of each later part. */
function markShowcasePart(part: number): string {
  return `(() => {
  const parts = ${String(SHOWCASE_PARTS)};
  const part = ${String(part)};
  const sections = [...document.querySelectorAll('main section[aria-labelledby]')].filter(
    (section) => section.parentElement.closest('section[aria-labelledby]') === null,
  );
  const counts = sections.map((section) => [...section.querySelectorAll('a[href], button, input, select, textarea, [tabindex]')].filter(
    (element) => element.tabIndex >= 0 && !element.disabled,
  ).length);
  const total = counts.reduce((sum, count) => sum + count, 0);
  const starts = [];
  let before = 0;
  counts.forEach((count, index) => {
    if (index > 0 && starts.length < parts - 1 && before >= (total * (starts.length + 1)) / parts) starts.push(index);
    before += count;
  });
  if (starts.length === parts - 1) {
    if (part > 1) sections[starts[part - 2]].setAttribute('data-e2e-part-start', '');
    if (part < parts) sections[starts[part - 1]].setAttribute('data-e2e-part-end', '');
  }
  return { sections: sections.length, starts };
})()`;
}

for (const pageCase of PAGES.filter(isShowcase)) {
  for (let part = 1; part <= SHOWCASE_PARTS; part += 1) {
    test(`@a11y-rulings D-05 no focused element on ${pageCase.name} computes to opacity 0 or visibility hidden while Tabbing, part ${String(part)} of ${String(SHOWCASE_PARTS)}`, async ({
      page,
      browserName,
    }) => {
      test.setTimeout(600_000);
      await page.setViewportSize(DESKTOP);
      await openPage(page, pageCase);
      const split = await page.evaluate<{ sections: number; starts: number[] }>(markShowcasePart(part));
      expect(split.starts, `${String(SHOWCASE_PARTS)} parts from ${String(split.sections)} sections`).toHaveLength(
        SHOWCASE_PARTS - 1,
      );

      const walk = await tabThrough(page);
      test.info().annotations.push({ type: 'd05-part', description: `${String(walk.stops)} stops, ended ${walk.end}` });
      expect(walk.stops).toBeGreaterThan(0);
      expect(walk.hidden).toEqual([]);
      // Each part must reach the next part's first section, and the last must go round the page, so no stop is left unchecked.
      if (part < SHOWCASE_PARTS) {
        expect(walk.end, 'the walk reached the next part').toBe('after');
      } else {
        const round = await lastPartWentRound(page, walk, browserName === 'webkit');
        test.info().annotations.push({ type: 'd05-end', description: round.why });
        expect(round.ok, `the walk went round the page: ${round.why}`).toBe(true);
      }
    });
  }
}

// WR-01 (wave 4 review): the last part's end check, on a small page. Part of the page is marked as the walk's part, as on
// the showcase; the page's last element is "Three".
const END_CHECK_PAGE = `<main>
  <section><button>Zero</button></section>
  <section data-e2e-part-start><button>One</button><button id="hold">Two</button><button>Three</button></section>
</main>`;

test('@a11y-rulings D-05 self-test: the last part fails a walk held on a control before the page ends', async ({
  page,
  browserName,
}) => {
  await page.setContent(END_CHECK_PAGE);
  await page.evaluate(() => {
    const scope = globalThis as unknown as {
      document: {
        getElementById: (id: string) => {
          addEventListener: (
            type: string,
            listener: (event: { key: string; preventDefault: () => void }) => void,
          ) => void;
        };
      };
    };
    scope.document.getElementById('hold').addEventListener('keydown', (event) => {
      if (event.key === 'Tab') event.preventDefault();
    });
  });

  const walk = await tabThrough(page);
  const round = await lastPartWentRound(page, walk, browserName === 'webkit');

  expect(walk.end, round.why).toBe('stuck');
  expect(round.ok, round.why).toBe(false);
});

test("@a11y-rulings D-05 self-test: the last part passes a walk that goes round from the page's last element", async ({
  page,
  browserName,
}) => {
  await page.setContent(END_CHECK_PAGE);

  const walk = await tabThrough(page);
  const round = await lastPartWentRound(page, walk, browserName === 'webkit');

  expect(walk.stops, round.why).toBe(3);
  expect(round.ok, round.why).toBe(true);
});

const SHOWCASE_LIGHT = PAGES.find((pageCase) => isShowcase(pageCase) && pageCase.theme === 'light');

function required<T>(value: T | undefined, what: string): T {
  if (value === undefined) {
    throw new Error(`sweep.ts no longer lists ${what}`);
  }
  return value;
}

/** The PhotoTile grips (the one element D-05 still hides at rest on hover devices): opacity and whether it is drawn. */
const READ_GRIPS = `(() => {
  ${EFFECTIVE_OPACITY}
  return [...document.querySelectorAll('[class*="group-focus-within/thumb:opacity-100"]')].map((element) => ({
    opacity: effectiveOpacity(element),
    drawn: element.getClientRects().length > 0,
  }));
})()`;

/** Every button the "three photos" case offers that is not aria-disabled: its name, opacity and whether it is drawn. */
const READ_PHOTO_CONTROLS = `(() => {
  ${EFFECTIVE_OPACITY}
  const root = document.querySelector('[data-case="uploader-with-images"]');
  return [...root.querySelectorAll('li button:not([aria-disabled="true"])')].map((element) => ({
    name: element.getAttribute('aria-label'),
    opacity: effectiveOpacity(element),
    drawn: element.getClientRects().length > 0,
  }));
})()`;

interface GripReading {
  readonly opacity: number;
  readonly drawn: boolean;
}

interface ControlReading extends GripReading {
  readonly name: string | null;
}

test('@a11y-rulings D-05 only the decorative grip is hidden at rest, and it shows on keyboard focus within the tile', async ({
  page,
}, testInfo) => {
  await openPage(page, required(SHOWCASE_LIGHT, '/dev/components'));

  // D-13 and D-14: Make Cover, the move buttons, Edit description and Delete are shown at full opacity at rest, on every device.
  const controls = await page.evaluate<ControlReading[]>(READ_PHOTO_CONTROLS);
  const names = controls.map((control) => control.name);
  for (const name of [
    'Make cover, photo 2',
    'Move photo 2 left',
    'Move photo 2 right',
    'Edit description of photo 2',
    'Delete photo 2',
  ]) {
    expect(names).toContain(name);
  }
  expect(controls.filter((control) => !control.drawn || control.opacity !== 1)).toEqual([]);

  const grips = await page.evaluate<GripReading[]>(READ_GRIPS);
  expect(grips.length).toBeGreaterThan(0);

  if (testInfo.project.use.hasTouch === true) {
    // `hover: none`: touch has no drag, so the grip is not drawn at all.
    expect(grips.every((grip) => !grip.drawn)).toBe(true);
    return;
  }
  // A hover device: hidden at rest, shown while a control inside the tile has keyboard focus.
  expect(grips.every((grip) => grip.drawn && grip.opacity === 0)).toBe(true);
  await page.locator('[data-case="uploader-with-images"]').getByRole('button', { name: 'Make cover, photo 2' }).focus();
  await settle(page);
  const focused = await page.evaluate<number[]>(`(() => {
    ${EFFECTIVE_OPACITY}
    const tile = document.activeElement.closest('li');
    return [...tile.querySelectorAll('[class*="group-focus-within/thumb:opacity-100"]')].map((element) => effectiveOpacity(element));
  })()`);
  expect(focused.length).toBeGreaterThan(0);
  expect(focused.every((opacity) => opacity === 1)).toBe(true);
});

/** Visible current/selected items and their inactive siblings, with their computed weight and style. */
interface CueReading {
  readonly current: readonly { readonly what: string; readonly weight: string; readonly style: string }[];
  readonly inactive: readonly { readonly what: string; readonly weight: string }[];
}

const READ_CUES = `(() => {
  ${EFFECTIVE_OPACITY}
  const visible = (element) => element.getClientRects().length > 0;
  const outsideDrawer = (element) => !element.closest('nav[aria-label="Mobile"]');
  const current = [
    ...document.querySelectorAll('[aria-current="page"]'),
    ...document.querySelectorAll('[role="tab"][aria-selected="true"]'),
  ].filter((element) => visible(element) && outsideDrawer(element));
  const inactive = [
    ...document.querySelectorAll('nav a:not([aria-current])'),
    ...document.querySelectorAll('[role="tab"][aria-selected="false"]'),
  ].filter((element) => visible(element) && outsideDrawer(element) && element.closest('nav[aria-label="Main"], nav[aria-label="Admin"], [role="tablist"]'));
  const read = (element) => ({ what: describe(element), weight: getComputedStyle(element).fontWeight, style: getComputedStyle(element).fontStyle });
  return { current: current.map(read), inactive: inactive.map(read) };
})()`;

for (const pageCase of PAGES) {
  test(`@a11y-rulings D-03 current and selected items on ${pageCase.name} are weight 700`, async ({ page }) => {
    test.setTimeout(isShowcase(pageCase) ? 120_000 : 60_000);
    const problems: string[] = [];
    let currentSeen = 0;
    for (const size of [DESKTOP, PHONE]) {
      await page.setViewportSize(size);
      if (size === DESKTOP) {
        await openPage(page, pageCase);
      }
      await settle(page);
      const cues = await page.evaluate<CueReading>(READ_CUES);
      currentSeen += cues.current.length;
      for (const item of cues.current) {
        if (item.weight !== '700') {
          problems.push(`${String(size.width)}px current ${item.what} is weight ${item.weight}`);
        }
      }
      for (const item of cues.inactive) {
        if (item.weight !== '600') {
          problems.push(`${String(size.width)}px inactive ${item.what} is weight ${item.weight}`);
        }
      }
    }
    // Every page has a current item somewhere: a sidebar or tab-bar item on the admin pages, and the showcase's
    // navigation and tab cases (its own sidebar marks none current, plan 02-34), and Home in the public header at `/`.
    expect(currentSeen).toBeGreaterThan(0);
    expect(problems).toEqual([]);
  });
}

/** Every visible "Manager" tag in the page's own sidebar, and whether it sits on the current row. */
const READ_MANAGER_TAGS = `(() => {
  ${EFFECTIVE_OPACITY}
  const side = document.querySelector('[data-ui="s-admin-side"]');
  const rows = [...side.querySelectorAll('nav a')];
  return rows.map((row) => {
    const tag = [...row.querySelectorAll('*')].find((element) => element.childElementCount === 0 && element.textContent === 'Manager');
    return {
      row: (row.textContent || '').replace('Manager', '').trim(),
      current: row.getAttribute('aria-current') === 'page',
      tag: tag === undefined ? null : { visible: tag.getClientRects().length > 0, opacity: effectiveOpacity(tag) },
    };
  });
})()`;

interface ManagerRow {
  readonly row: string;
  readonly current: boolean;
  readonly tag: { readonly visible: boolean; readonly opacity: number } | null;
}

for (const pageCase of PAGES.filter((candidate) => candidate.admin)) {
  test(`@a11y-rulings D-BL-02 the current sidebar row on ${pageCase.name} hides the Manager tag`, async ({ page }) => {
    await page.setViewportSize(DESKTOP);
    await openPage(page, pageCase);

    const rows = await page.evaluate<ManagerRow[]>(READ_MANAGER_TAGS);
    const users = rows.find((row) => row.row === 'Users');
    expect(users?.tag, 'the Users row has a Manager tag in the DOM').not.toBeNull();
    // The Users page itself is a real, signed-in page (e2e/users.spec.ts checks its hidden tag), so none of these is current.
    expect(users?.current).toBe(false);
    // FYI-01: the tag on a row that is not current shows at full opacity.
    expect(users?.tag).toEqual({ visible: true, opacity: 1 });
  });
}

interface DrawerLink {
  readonly text: string;
  readonly current: string | null;
  readonly weight: string;
  readonly fontStyle: string;
}

test('@a11y-rulings O-3 the current public drawer link is 800 italic with aria-current="page"', async ({ page }) => {
  await page.setViewportSize(PHONE);
  await openPage(page, required(SHOWCASE_LIGHT, '/dev/components'));
  const drawer = page.locator('[data-case="site-header-drawer-open"]').getByRole('navigation', { name: 'Mobile' });
  await expect(drawer).toBeVisible();

  const links = await page.evaluate<
    DrawerLink[]
  >(`[...document.querySelectorAll('[data-case="site-header-drawer-open"] nav[aria-label="Mobile"] a')].map((element) => ({
    text: (element.textContent || '').trim(),
    current: element.getAttribute('aria-current'),
    weight: getComputedStyle(element).fontWeight,
    fontStyle: getComputedStyle(element).fontStyle,
  }))`);
  const current = links.filter((link) => link.current === 'page');
  expect(current).toEqual([{ text: 'Home', current: 'page', weight: '800', fontStyle: 'italic' }]);
  for (const link of links.filter((candidate) => candidate.current === null)) {
    expect(link.fontStyle, `${link.text} is upright`).toBe('normal');
  }
});

/** The animation names of every element in a layer: the dialog layer (overlay root and below) or the toast layer. */
function readAnimations(selector: string): string {
  return `(() => {
    const roots = [...document.querySelectorAll('${selector}')];
    const names = new Set();
    for (const root of roots) {
      for (const element of [root, ...root.querySelectorAll('*')]) names.add(getComputedStyle(element).animationName);
    }
    return [...names].sort();
  })()`;
}

const ENTRY_ANIMATIONS = ['csp-fade', 'csp-rise', 'csp-slide'];

/** Opens a demo dialog, reads its layer's animation names, then closes it with Esc. */
async function dialogAnimations(page: Page, trigger: string): Promise<string[]> {
  await page.getByRole('button', { name: trigger, exact: true }).click();
  await expect(page.getByRole('dialog')).toBeVisible();
  const names = await page.evaluate<string[]>(readAnimations('[data-ui="s-overlay"], [role="dialog"]'));
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toHaveCount(0);
  return names;
}

/** Raises the success toast, reads the toast layer's animation names, then dismisses it. */
async function toastAnimations(page: Page): Promise<string[]> {
  await page.getByRole('button', { name: 'Show success toast' }).click();
  const layer = page.locator('[data-ui="s-toast-layer"]');
  const dismiss = layer.getByRole('button', { name: 'Dismiss' });
  // O-7: the toast timers pause while focus is inside the layer. Focusing Dismiss at once (no stability wait, unlike hover or click)
  // keeps the success toast up for the reading and the click, even on a slow phone engine where its own timer would run out first.
  await dismiss.focus();
  await expect(layer.getByText('Payment added')).toBeVisible();
  const names = await page.evaluate<string[]>(readAnimations('[data-ui="s-toast-layer"] > *'));
  await dismiss.click();
  await expect(layer.getByText('Payment added')).toHaveCount(0);
  return names;
}

const READ_SKELETONS = `[...document.querySelectorAll('[class*="animate-csp-shimmer"]')].map((element) => getComputedStyle(element).animationName)`;

test('@a11y-rulings O-6 under reduced motion the skeleton, modal, slide-over and toast animations are none', async ({
  page,
}) => {
  test.setTimeout(300_000);
  await page.setViewportSize(DESKTOP);
  await openPage(page, required(SHOWCASE_LIGHT, '/dev/components'));

  // Control: without the preference the same elements do animate, so the reduced-motion readings below can fail.
  await page.emulateMedia({ reducedMotion: 'no-preference' });
  const shimmering = await page.evaluate<string[]>(READ_SKELETONS);
  expect(shimmering.length).toBeGreaterThan(0);
  expect(new Set(shimmering)).toEqual(new Set(['csp-shimmer']));
  expect((await dialogAnimations(page, 'Open Add Payment')).some((name) => ENTRY_ANIMATIONS.includes(name))).toBe(true);
  expect((await dialogAnimations(page, 'Open Add User')).some((name) => ENTRY_ANIMATIONS.includes(name))).toBe(true);
  expect(await toastAnimations(page)).toContain('csp-rise');

  await page.emulateMedia({ reducedMotion: 'reduce' });
  expect(new Set(await page.evaluate<string[]>(READ_SKELETONS))).toEqual(new Set(['none']));
  expect(await dialogAnimations(page, 'Open Add Payment')).toEqual(['none']);
  expect(await dialogAnimations(page, 'Open Add User')).toEqual(['none']);
  expect(await toastAnimations(page)).toEqual(['none']);
});
