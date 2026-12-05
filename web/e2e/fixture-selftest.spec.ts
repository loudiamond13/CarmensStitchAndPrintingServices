// Fixture self-tests (QUAL-04, A11Y-01): each E2E guard must catch its own class of failure in every engine (chromium,
// firefox, webkit; the phone projects skip this file in playwright.config.ts). Each test provokes exactly one finding on
// the real home page, inspects it through the guard, proves the guard's end-of-test check would fail on it, and then
// takes (clears) the record, so the auto check passes. One more test proves the axe check stays fast on a large page, and
// two prove the D-71 re-check: a target only a sticky bar partly covers passes once scrolled clear, one still covered fails.
// Nothing here uses test.fail(), which could hide a real failure.
// Page scripts are strings: the e2e TypeScript program has no DOM types, and Playwright evaluates them outside the CSP.
import type { Page } from '@playwright/test';
import { assertNoFindings, expect, expectNoAxeViolations, listFindings, pageAxe, test } from './fixtures.ts';
import type { Guard } from './fixtures.ts';
import { ensureDemoSiteContent, isDemoSeeded } from './site-content-lock.ts';

// Home lists the demo shown orders, so the demo content is put in place first (once per worker, under the site content lock).
// Only the first test of a worker waits for the lock, so only it gets the long budget.
test.beforeEach(async ({ request }, testInfo) => {
  if (!isDemoSeeded()) testInfo.setTimeout(testInfo.timeout + 480_000);
  await ensureDemoSiteContent(request);
});

const DELIBERATE = 'e2e fixture: deliberate console error';

// An empty region to scope an axe check to, beside the page's own content.
const INSERT_EMPTY_REGION = `(() => {
  const region = document.createElement('div');
  region.id = 'e2e-axe-scope';
  document.body.append(region);
})()`;

// Resolves true once the browser reports the blocked <style> element (false after 5 s, so a missing report fails the
// assertion instead of hanging the test).
const INSERT_STYLE = `new Promise((resolve) => {
  const timer = setTimeout(() => resolve(false), 5000);
  document.addEventListener('securitypolicyviolation', () => { clearTimeout(timer); resolve(true); }, { once: true });
  const style = document.createElement('style');
  style.textContent = 'main { outline: 4px solid red; }';
  document.head.append(style);
})`;

const INSERT_UNLABELLED_IMAGE = `(() => {
  const image = document.createElement('img');
  image.src = '/mark.svg';
  (document.querySelector('main') ?? document.body).append(image);
})()`;

// A labelled picker with 3,000 options, like the Paid by picker once the shared CSPS_E2E database holds that many staff.
const INSERT_LONG_PICKER = `(() => {
  const label = document.createElement('label');
  label.textContent = 'Paid by';
  const select = document.createElement('select');
  for (let index = 0; index < 3000; index += 1) {
    const option = document.createElement('option');
    option.textContent = 'Staff member ' + String(index);
    select.append(option);
  }
  label.append(select);
  (document.querySelector('main') ?? document.body).append(label);
})()`;

// A tall page with a sticky 64px bottom bar (one full-size link) and a 296x44 button with 9px showing above the bar. The
// bar is sticky like the app's own bars: axe 4.13 does not count a position: fixed bar as covering a target. With
// `overlay`, an in-content link also stacks over the button's lower 35px. Built with CSSOM only: the CSP bans style attributes.
// It waits until the scroll position stops moving: WebKit moves it again a frame or two after scrollTo.
function insertBarCoveredButton(overlay: boolean): string {
  return `(async () => {
  const spacer = document.createElement('div');
  spacer.style.height = '3000px';
  document.body.append(spacer);
  const bar = document.createElement('div');
  bar.style.position = 'sticky';
  bar.style.bottom = '0';
  bar.style.height = '64px';
  bar.style.background = '#fff';
  bar.style.zIndex = '3';
  const barLink = document.createElement('a');
  barLink.href = '#e2e-fixture-bar';
  barLink.textContent = 'Bar link';
  barLink.style.display = 'block';
  barLink.style.height = '64px';
  barLink.style.color = '#000';
  bar.append(barLink);
  document.body.append(bar);
  window.scrollTo({ top: 100, behavior: 'instant' });
  let steady = 0;
  let last = -1;
  while (steady < 5) {
    await new Promise((resolve) => requestAnimationFrame(resolve));
    steady = window.scrollY === last ? steady + 1 : 0;
    last = window.scrollY;
  }
  const top = window.scrollY + window.innerHeight - 64 - 9;
  const button = document.createElement('button');
  button.type = 'button';
  button.id = 'e2e-fixture-covered';
  button.textContent = 'Covered target';
  button.style.position = 'absolute';
  button.style.left = '8px';
  button.style.top = top + 'px';
  button.style.width = '296px';
  button.style.height = '44px';
  button.style.zIndex = '1';
  button.style.background = '#fff';
  button.style.color = '#000';
  button.style.border = '1px solid #000';
  document.body.append(button);
  if (${String(overlay)}) {
    const link = document.createElement('a');
    link.href = '#e2e-fixture-overlay';
    link.textContent = 'Overlay link';
    link.style.position = 'absolute';
    link.style.left = '8px';
    link.style.top = (top + 9) + 'px';
    link.style.width = '296px';
    link.style.height = '35px';
    link.style.zIndex = '2';
    link.style.background = '#fff';
    link.style.color = '#000';
    document.body.append(link);
  }
  await new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)));
})()`;
}

/** Fetches a same-origin path from the page and returns the status. */
function fetchStatus(path: string): string {
  return `fetch(${JSON.stringify(path)}).then((response) => response.status)`;
}

test('@fixture a console error is caught', async ({ page, guard }) => {
  await page.goto('/');
  expect(listFindings(await guard.peek())).toEqual([]);

  await page.evaluate(`console.error(${JSON.stringify(DELIBERATE)})`);
  const record = await guard.take();

  expect(record.console).toEqual([expect.stringContaining(`console.error: ${DELIBERATE}`)]);
  expect(record.pageErrors).toEqual([]);
  expect(record.cspViolations).toEqual([]);
  expect(record.failedResponses).toEqual([]);
  expect(() => {
    assertNoFindings(record);
  }).toThrow(DELIBERATE);
});

test('@fixture a CSP violation (an injected <style> element) is caught', async ({ page, guard }) => {
  await page.goto('/');
  expect(listFindings(await guard.peek())).toEqual([]);

  expect(await page.evaluate<boolean>(INSERT_STYLE)).toBe(true);
  const record = await guard.take();

  // style-src-elem where the engine reports the specific directive, style-src where it reports the fallback.
  expect(record.cspViolations.map((violation) => violation.directive)).toEqual([
    expect.stringMatching(/^style-src(-elem)?$/),
  ]);
  expect(() => {
    assertNoFindings(record);
  }).toThrow(/csp: style-src/);
});

test('@fixture an unlabelled image fails the axe check', async ({ page, guard }) => {
  await page.goto('/');
  await expectNoAxeViolations(page);

  await page.evaluate(INSERT_UNLABELLED_IMAGE);

  await expect(expectNoAxeViolations(page)).rejects.toThrow(/image-alt/);
  expect(listFindings(await guard.take())).toEqual([]);
});

test('@fixture a scoped axe check ignores a finding outside its scope and still finds one inside it', async ({
  page,
  guard,
}) => {
  await page.goto('/');
  await page.evaluate(INSERT_EMPTY_REGION);
  // The image must land inside main, so wait for the app to draw it first.
  await page.locator('main').waitFor();
  await page.evaluate(INSERT_UNLABELLED_IMAGE);

  await expectNoAxeViolations(page, '#e2e-axe-scope');
  await expect(expectNoAxeViolations(page, 'main')).rejects.toThrow(/image-alt/);
  await expect(expectNoAxeViolations(page)).rejects.toThrow(/image-alt/);
  expect(listFindings(await guard.take())).toEqual([]);
});

// Every option is a passing axe node. The check must not spend time per passing node: WebKit took about 25 s per check on
// the Add Expense dialog's 2,300 options and @expenses-add timed out (debug session expenses-add-save-slow).
test('@fixture the axe check takes seconds, not minutes, on a page with thousands of passing nodes', async ({
  page,
}) => {
  await page.goto('/');
  await page.evaluate(INSERT_LONG_PICKER);

  const started = Date.now();
  await expectNoAxeViolations(page);
  expect(Date.now() - started).toBeLessThan(10_000);
});

test('@fixture a target only a sticky bar partly covers passes the axe check once scrolled clear, and the scroll position is kept', async ({
  page,
}) => {
  await page.goto('/');
  await page.evaluate(insertBarCoveredButton(false));
  const scrollBefore = await page.evaluate<number>('window.scrollY');

  const direct = await pageAxe(page).analyze();
  const targetSize = direct.violations.find((violation) => violation.id === 'target-size');
  expect(targetSize?.nodes.map((node) => node.target.join(' '))).toEqual(['#e2e-fixture-covered']);

  await expectNoAxeViolations(page);
  expect(await page.evaluate<number>('window.scrollY')).toBe(scrollBefore);
});

test('@fixture a target still covered after it is scrolled clear fails the axe check', async ({ page }) => {
  await page.goto('/');
  await page.evaluate(insertBarCoveredButton(true));

  await expect(expectNoAxeViolations(page)).rejects.toThrow(
    /^axe found 1 violation\(s\):\ntarget-size: #e2e-fixture-covered$/,
  );
});

test('@fixture an unexpected same-origin 404 is caught, and a declared one is not', async ({
  page,
  guard,
  baseURL,
  browserName,
}) => {
  await page.goto('/');
  guard.expectStatus('/e2e-fixture-declared.js', 404);

  expect(await page.evaluate<number>(fetchStatus('/e2e-fixture-declared.js'))).toBe(404);
  expect(await page.evaluate<number>(fetchStatus('/e2e-fixture-undeclared.js'))).toBe(404);
  // Chromium and WebKit also log each failed load to the console, in request order, so once the undeclared line is
  // there the declared one would be too. Firefox logs neither.
  if (browserName !== 'firefox') {
    await expect
      .poll(async () => (await guard.peek()).console.some((line) => line.includes('/e2e-fixture-undeclared.js')))
      .toBe(true);
  }
  const record = await guard.take();

  expect(record.failedResponses).toEqual([`404 GET ${String(baseURL)}/e2e-fixture-undeclared.js`]);
  expect(record.console.every((line) => line.includes('/e2e-fixture-undeclared.js'))).toBe(true);
  expect(() => {
    assertNoFindings(record);
  }).toThrow('response: 404 GET');
});

// TOOL-WR-14: a same-origin request that fails at network level gets no response event (and Firefox writes no console
// line for it), so the guard records requestfailed too. A cancellation (navigation, AbortController) is not a failure.
test('@fixture a same-origin request that fails at network level is caught, and a declared one is not', async ({
  page,
  guard,
  baseURL,
}) => {
  await page.goto('/');
  await page.route('**/e2e-fixture-reset*.js', (route) => route.abort('connectionreset'));
  guard.expectFailure('/e2e-fixture-reset-declared.js');

  await page.evaluate(`fetch('/e2e-fixture-reset-declared.js').then(() => 'ok', () => 'failed')`);
  expect(await page.evaluate<string>(`fetch('/e2e-fixture-reset.js').then(() => 'ok', () => 'failed')`)).toBe('failed');
  await expect.poll(async () => (await guard.peek()).failedResponses.length).toBe(1);
  const record = await guard.take();

  expect(record.failedResponses).toEqual([
    expect.stringMatching(new RegExp(`^failed GET ${String(baseURL)}/e2e-fixture-reset\\.js \\(.+\\)$`)),
  ]);
  expect(() => {
    assertNoFindings(record);
  }).toThrow('response: failed GET');
});

// An allowance can end part way through a test: a failure after that is a finding again (flow 6 of the keyboard pass).
test('@fixture a network failure allowance covers nothing once it is ended', async ({ page, guard, baseURL }) => {
  await page.goto('/');
  await page.route('**/e2e-fixture-ended*.js', (route) => route.abort('connectionreset'));
  const end = guard.expectFailure('/e2e-fixture-ended');

  expect(await page.evaluate<string>(`fetch('/e2e-fixture-ended-1.js').then(() => 'ok', () => 'failed')`)).toBe(
    'failed',
  );
  expect((await guard.peek()).failedResponses).toEqual([]);
  end();
  expect(await page.evaluate<string>(`fetch('/e2e-fixture-ended-2.js').then(() => 'ok', () => 'failed')`)).toBe(
    'failed',
  );
  await expect.poll(async () => (await guard.peek()).failedResponses.length).toBe(1);
  const record = await guard.take();

  expect(record.failedResponses).toEqual([
    expect.stringMatching(new RegExp(`^failed GET ${String(baseURL)}/e2e-fixture-ended-2\\.js \\(.+\\)$`)),
  ]);
  expect(() => {
    assertNoFindings(record);
  }).toThrow('response: failed GET');
});

// WebKit's page error for a fetch that was cancelled (the page navigated on): the guard ignores exactly this wording, for the app's
// own host under /api/, in WebKit only (D-111). Playwright reports it without the "Fetch API cannot load https:" start, as seen in a
// real WebKit run: "/localhost:5199/api/v1/dashboard/chart?months=6 due to access control checks." Each throw runs in its own timer,
// so the sentinel arriving means the ones before it have been handled.
const SENTINEL = 'e2e fixture: sentinel page error';

function throwsInOrder(messages: readonly string[]): string {
  return `(() => {
  ${JSON.stringify([...messages, SENTINEL])}.forEach((message, index) => {
    setTimeout(() => { throw new Error(message); }, index * 20);
  });
})()`;
}

const cancelledFetch = (hostAndPath: string): string => `/${hostAndPath} due to access control checks.`;

test("@fixture WebKit's cancelled /api/ request page error is ignored in WebKit only, and is a finding in the other engines", async ({
  page,
  guard,
  baseURL,
  browserName,
}) => {
  await page.goto('/');
  const host = new URL(String(baseURL)).host;
  const messages = [
    cancelledFetch(`${host}/api/v1/dashboard/summary`),
    cancelledFetch(`${host}/api/v1/dashboard/chart?months=6`),
  ];

  await page.evaluate(throwsInOrder(messages));
  await expect.poll(async () => (await guard.peek()).pageErrors.includes(SENTINEL)).toBe(true);
  const record = await guard.take();

  if (browserName === 'webkit') {
    expect(record.pageErrors).toEqual([SENTINEL]);
  } else {
    expect(record.pageErrors).toEqual([...messages, SENTINEL]);
    expect(() => {
      assertNoFindings(record);
    }).toThrow(`pageerror: ${String(messages[0])}`);
  }
});

test('@fixture the WebKit cancelled-request wording is still a finding for another path, another host or extra text, in every engine', async ({
  page,
  guard,
  baseURL,
}) => {
  await page.goto('/');
  const host = new URL(String(baseURL)).host;
  const good = cancelledFetch(`${host}/api/v1/dashboard/summary`);
  const messages = [
    cancelledFetch(`${host}/assets/index.js`),
    cancelledFetch(`${host}/apiary/v1/dashboard/summary`),
    cancelledFetch(`${host}/api/../assets/index.js`),
    cancelledFetch('example.invalid/api/v1/dashboard/summary'),
    cancelledFetch(`${host}.example.invalid/api/v1/dashboard/summary`),
    `${good} Extra.`,
    `Fetch API cannot load https:${good}`,
    `TypeError: ${good}`,
    `/${host}/api/v1/dashboard/summary due to a network error.`,
  ];

  await page.evaluate(throwsInOrder(messages));
  await expect.poll(async () => (await guard.peek()).pageErrors.includes(SENTINEL)).toBe(true);
  const record = await guard.take();

  expect(record.pageErrors).toEqual([...messages, SENTINEL]);
  expect(() => {
    assertNoFindings(record);
  }).toThrow(`pageerror: ${String(messages[0])}`);
});

// Firefox's console line for a font download cut off by a navigation, word for word as Firefox writes it (14 D-69, R-21).
const FIREFOX_FONT_ABORT = 'downloadable font: download failed';
const abortedFontLine = (source: string, status = '2152398850', family = 'Archivo Variable'): string =>
  `[JavaScript Error: "${FIREFOX_FONT_ABORT} (font-family: "${family}" style:normal weight:100..900 width:100 src index:0): status=${status} source: ${source}"]`;

/** Writes each line with console.error in the page, then a sentinel line, and waits until the guard has the sentinel. */
async function logInOrder(page: Page, guard: Guard, lines: readonly string[]): Promise<void> {
  await page.evaluate(
    (all) => {
      for (const line of all) {
        console.error(line);
      }
    },
    [...lines, DELIBERATE],
  );
  await expect.poll(async () => (await guard.peek()).console.some((line) => line.includes(DELIBERATE))).toBe(true);
}

test("@fixture Firefox's aborted font line for the app's own /assets/ woff2 is ignored in Firefox only", async ({
  page,
  guard,
  baseURL,
  browserName,
}) => {
  await page.goto('/');
  const line = abortedFontLine(`${String(baseURL)}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2`);

  await logInOrder(page, guard, [line]);
  const record = await guard.take();

  if (browserName === 'firefox') {
    expect(record.console).toEqual([expect.stringContaining(DELIBERATE)]);
  } else {
    expect(record.console).toEqual([expect.stringContaining(line), expect.stringContaining(DELIBERATE)]);
  }
});

test("@fixture the Firefox font line for the app's other font, Barlow Condensed, is ignored in Firefox only", async ({
  page,
  guard,
  baseURL,
  browserName,
}) => {
  await page.goto('/');
  const line = abortedFontLine(
    `${String(baseURL)}/assets/barlow-condensed-latin-700-normal-C4zznr8T.woff2`,
    '2152398850',
    'Barlow Condensed',
  );

  await logInOrder(page, guard, [line]);
  const record = await guard.take();

  if (browserName === 'firefox') {
    expect(record.console).toEqual([expect.stringContaining(DELIBERATE)]);
  } else {
    expect(record.console).toEqual([expect.stringContaining(line), expect.stringContaining(DELIBERATE)]);
  }
});

test('@fixture the Firefox font line is still a finding as a console warning, in every engine', async ({
  page,
  guard,
  baseURL,
}) => {
  await page.goto('/');
  const line = abortedFontLine(`${String(baseURL)}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2`);

  await page.evaluate(
    ([warning, sentinel]) => {
      console.warn(warning);
      console.error(sentinel);
    },
    [line, DELIBERATE],
  );
  await expect.poll(async () => (await guard.peek()).console.some((entry) => entry.includes(DELIBERATE))).toBe(true);
  const record = await guard.take();

  expect(record.console).toEqual([
    expect.stringContaining(`console.warning: ${line}`),
    expect.stringContaining(DELIBERATE),
  ]);
});

test('@fixture the Firefox font wording is still a finding for another host, path, file type, status, family, query, fragment or extra text, in every engine', async ({
  page,
  guard,
  baseURL,
}) => {
  await page.goto('/');
  const own = String(baseURL);
  const host = new URL(own).host;
  const lines = [
    abortedFontLine('https://example.invalid/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2'),
    abortedFontLine(`https://${host}.example.invalid/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2`),
    abortedFontLine(`${own}/fonts/archivo-latin-ext-wght-normal-C4zznr8T.woff2`),
    abortedFontLine(`${own}/assets/../archivo-latin-ext-wght-normal-C4zznr8T.woff2`),
    abortedFontLine(`${own}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff`),
    abortedFontLine(`${own}/assets/index-C4zznr8T.js`),
    abortedFontLine(`${own}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2`, '2147746065'),
    abortedFontLine(`${own}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2`, '2152398850', 'Comic Sans MS'),
    abortedFontLine(`${own}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2?x=1`),
    abortedFontLine(`${own}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2#x`),
    abortedFontLine(`${own}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2?`),
    `${abortedFontLine(`${own}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2`)} Extra.`,
    `Note: ${abortedFontLine(`${own}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2`)}`,
    `${FIREFOX_FONT_ABORT} (font-family: "Archivo Variable"): status=2152398850 source: ${own}/assets/archivo-latin-ext-wght-normal-C4zznr8T.woff2`,
  ];

  await logInOrder(page, guard, lines);
  const record = await guard.take();

  expect(record.console).toEqual([
    ...lines.map((line) => expect.stringContaining(line)),
    expect.stringContaining(DELIBERATE),
  ]);
  expect(() => {
    assertNoFindings(record);
  }).toThrow(FIREFOX_FONT_ABORT);
});

// Firefox's console warning when a script measures layout before the page has fully loaded, word for word as Firefox writes
// it (14 D-145). `file` names the script that did the measuring: `debugger eval code` is a script the test ran through
// page.evaluate (the @layout-shift cases), anything else is the app's own file.
const FORCED_LAYOUT_WORDS =
  'Layout was forced before the page was fully loaded. If stylesheets are not yet loaded this may cause a flash of unstyled content.';
const forcedLayoutLine = (file = 'debugger eval code', words = FORCED_LAYOUT_WORDS): string =>
  `[JavaScript Warning: "${words}" {file: "${file}" line: 393}]`;

/** Writes each line with console.warn in the page, then a sentinel error line, and waits until the guard has the sentinel. */
async function warnInOrder(page: Page, guard: Guard, lines: readonly string[]): Promise<void> {
  await page.evaluate(
    (all) => {
      for (const line of all.slice(0, -1)) {
        console.warn(line);
      }
      console.error(all.at(-1));
    },
    [...lines, DELIBERATE],
  );
  await expect.poll(async () => (await guard.peek()).console.some((line) => line.includes(DELIBERATE))).toBe(true);
}

test("@fixture Firefox's forced-layout warning from the test's own script (debugger eval code) is ignored in Firefox only", async ({
  page,
  guard,
  browserName,
}) => {
  await page.goto('/');
  const line = forcedLayoutLine();

  await warnInOrder(page, guard, [line]);
  const record = await guard.take();

  if (browserName === 'firefox') {
    expect(record.console).toEqual([expect.stringContaining(DELIBERATE)]);
  } else {
    expect(record.console).toEqual([
      expect.stringContaining(`console.warning: ${line}`),
      expect.stringContaining(DELIBERATE),
    ]);
  }
});

test("@fixture Firefox's forced-layout warning is still a finding for another file, other words, extra text or a console error, in every engine", async ({
  page,
  guard,
  baseURL,
}) => {
  await page.goto('/');
  const own = String(baseURL);
  const warnings = [
    forcedLayoutLine(`${own}/assets/index-C4zznr8T.js`),
    forcedLayoutLine('debugger eval code and more'),
    forcedLayoutLine('Debugger eval code'),
    forcedLayoutLine('debugger eval code', `${FORCED_LAYOUT_WORDS} Extra.`),
    forcedLayoutLine('debugger eval code', 'Layout was forced.'),
    `${forcedLayoutLine()} Extra.`,
    `Note: ${forcedLayoutLine()}`,
    `[JavaScript Warning: "Some other warning." {file: "debugger eval code" line: 393}]`,
  ];

  await warnInOrder(page, guard, warnings);
  // The right words and file, but as a console error, are a finding too.
  await page.evaluate((line) => {
    console.error(line);
  }, forcedLayoutLine());
  await expect
    .poll(async () =>
      (await guard.peek()).console.some((entry) => entry.startsWith(`console.error: ${forcedLayoutLine()}`)),
    )
    .toBe(true);
  const record = await guard.take();

  expect(record.console).toEqual([
    ...warnings.map((line) => expect.stringContaining(`console.warning: ${line}`)),
    expect.stringContaining(DELIBERATE),
    expect.stringContaining(`console.error: ${forcedLayoutLine()}`),
  ]);
  expect(() => {
    assertNoFindings(record);
  }).toThrow('Layout was forced');
});

// A real cut-off download: the latin-ext Archivo file is held back, text that needs it is drawn, and the page moves on.
test('@fixture a font download a navigation cuts off is no finding, and Firefox really wrote its line', async ({
  page,
  guard,
  browserName,
}) => {
  const written: string[] = [];
  page.on('console', (message) => {
    if (message.text().includes(FIREFOX_FONT_ABORT)) written.push(message.text());
  });
  await page.goto('/');
  await page.locator('main').waitFor();
  let held = 0;
  await page.route('**/assets/archivo-latin-ext-*.woff2', () => {
    held += 1;
  });
  await page.evaluate(() => {
    const scope = globalThis as unknown as {
      document: { createElement: (tag: string) => { textContent: string }; querySelector: (s: string) => unknown };
    };
    const paragraph = scope.document.createElement('p');
    paragraph.textContent = '₱ 12,450.00 ĀāĂ';
    (scope.document.querySelector('main') as { append: (node: unknown) => void }).append(paragraph);
  });
  await expect.poll(() => held).toBe(1);

  await page.goto('/products');
  await page.locator('main').waitFor();
  if (browserName === 'firefox') {
    await expect.poll(() => written.length).toBeGreaterThan(0);
  }
  const record = await guard.take();

  expect(record.console).toEqual([]);
  expect(written.length > 0).toBe(browserName === 'firefox');
});

test('@fixture a second page of the same context is guarded too', async ({ page, guard }) => {
  await page.goto('/');
  const second = await page.context().newPage();
  await second.goto('/');
  await second.evaluate(`console.error(${JSON.stringify(DELIBERATE)})`);
  await second.close();
  const record = await guard.take();

  expect(record.console).toEqual([expect.stringContaining(`console.error: ${DELIBERATE}`)]);
  expect(() => {
    assertNoFindings(record);
  }).toThrow(DELIBERATE);
});
