// @ts-check
// `node web/scripts/lighthouse-live.mjs --origin <site address>` (PERF-07, 14 D-05, D-44, plan 14-20): the Lighthouse part of
// the owner-started live audit (.github/workflows/live-audit.yml). It scores the seven public pages of a site that is already
// running, from the GitHub runner, with the same mobile profile and the same limits as the CI gate (scripts/lighthouse.mjs):
// every category 0.95 or more, CLS < 0.05, TBT < 200 ms, and LCP printed but report-only (11 D-29).
//   - It starts no host and builds nothing. It only reads the pages (GET), like any visitor.
//   - It needs no run lock and no wait for the shared machine, because it runs on GitHub, not on the owner's PC.
//   - A page that fails to produce a report is run again twice after a 15 second pause (NO_NAVSTART); one page that still
//     fails never hides the others, so one press shows every score. The job fails when any page misses a limit.
//   - A page under 0.95 on the runner is re-run on the owner's PC before it is called a real miss (14 D-44).
// Each JSON report goes to the git-ignored artifacts/lighthouse-live/ folder. The site address is the live site's real
// one, so it is never printed. Guide: docs/web/release-gates.md.
import { appendFileSync, existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { assertGateReport, layoutShiftCulprits, lcpMilliseconds, THRESHOLDS } from './lighthouse-assert.mjs';
import { PAGE_PAUSE_MS, PAGE_RETRIES, playwrightChromium, runLighthousePage } from './lighthouse.mjs';
import { BAD_ORIGIN, originFromArgs } from './live-checks.mjs';

export { originFromArgs };

/** The seven public pages that are scored, Home first (14 D-05). */
export const LIVE_PAGES = Object.freeze([
  '/',
  '/products',
  '/gallery',
  '/contact',
  '/privacy',
  '/terms',
  '/accessibility',
]);

/** Where the reports go; the Home report is report.json and the others are report-<page>.json. */
export const LIVE_REPORT_DIRECTORY = fileURLToPath(new URL('../../artifacts/lighthouse-live/', import.meta.url));

/**
 * @param {string} page one of LIVE_PAGES.
 * @returns {string} where the JSON report of that page is written.
 */
export function liveReportPath(page) {
  return path.join(LIVE_REPORT_DIRECTORY, page === '/' ? 'report.json' : `report-${page.replace(/^\//, '')}.json`);
}

/**
 * @param {string} origin a plain https origin.
 * @param {string} page one of LIVE_PAGES.
 * @returns {string}
 */
export function liveUrl(origin, page) {
  return `${origin}${page}`;
}

/**
 * @typedef {{ runPage(url: string, reportPath: string): number, readReport(file: string): unknown, log(line: string): void, summary?(text: string): void, sleep?(ms: number): Promise<void> }} Deps
 */

/**
 * The one-line LCP table printed after the last page: the target is the limit in THRESHOLDS, kept report-only by 11 D-29.
 * @param {readonly { page: string, lcp: number | null }[]} rows
 * @returns {string}
 */
function lcpTable(rows) {
  const target = THRESHOLDS.metrics.find((metric) => metric.id === 'largest-contentful-paint')?.below;
  const cells = rows.map(({ page, lcp }) => `${page} ${lcp === null ? 'no value' : `${String(lcp)} ms`}`);
  return `LCP by page (target ${String(target)} ms, report only, 11 D-29): ${cells.join(', ')}`;
}

/**
 * Scores every public page of one origin and checks every report with the CI rule.
 * @param {string} origin a plain https origin.
 * @param {Deps} deps
 * @returns {Promise<number>} 0 when every page produced a report that passed; otherwise 1.
 */
export async function runLiveLighthouse(origin, deps) {
  /** @type {Set<string>} */
  const noReport = new Set();
  for (const [index, page] of LIVE_PAGES.entries()) {
    if (index > 0) {
      await deps.sleep?.(PAGE_PAUSE_MS);
    }
    const url = liveUrl(origin, page);
    const reportPath = liveReportPath(page);
    let status = deps.runPage(url, reportPath);
    for (let attempt = 1; status !== 0 && attempt <= PAGE_RETRIES; attempt += 1) {
      deps.log(
        `lighthouse ${page}: run ${String(attempt)} of ${String(PAGE_RETRIES + 1)} failed with exit code ${String(status)}, running it again.`,
      );
      await deps.sleep?.(PAGE_PAUSE_MS);
      status = deps.runPage(url, reportPath);
    }
    if (status !== 0) {
      deps.log(`lighthouse ${page}: no report after ${String(PAGE_RETRIES + 1)} runs, so the page counts as failed.`);
      noReport.add(page);
    }
  }

  let failed = noReport.size > 0;
  /** @type {{ page: string, lcp: number | null }[]} */
  const lcpByPage = [];
  for (const page of LIVE_PAGES) {
    if (noReport.has(page)) {
      continue;
    }
    const reportPath = liveReportPath(page);
    const prefix = `lighthouse ${page}:`;
    const report = deps.readReport(reportPath);
    const result = assertGateReport(report);
    for (const line of result.lines) {
      deps.log(`${prefix} ${line}`);
    }
    for (const failure of result.failures) {
      deps.log(`${prefix} ${failure}`);
    }
    for (const warning of result.warnings) {
      deps.log(`${prefix} WAIVED ${warning}`);
    }
    // The run page shows the scores and the waived LCP value against its target on every run.
    deps.summary?.(`### Lighthouse ${page}\n\n${result.lines.map((line) => `- ${line}`).join('\n')}\n`);
    if (!result.passed) {
      failed = true;
      for (const line of layoutShiftCulprits(report)) {
        deps.log(`${prefix} ${line}`);
      }
    }
    deps.log(
      result.passed
        ? `${prefix} passed`
        : `${prefix} ${String(result.failures.length)} threshold(s) missed; a score under 0.95 is re-run on the owner's PC before it counts (14 D-44)`,
    );
    lcpByPage.push({ page, lcp: lcpMilliseconds(report) });
  }
  deps.log(`lighthouse: ${lcpTable(lcpByPage)}`);
  return failed ? 1 : 0;
}

/**
 * @param {readonly string[]} args
 * @returns {Promise<number>}
 */
async function main(args) {
  const origin = originFromArgs(args);
  if (origin === null) {
    process.stderr.write(`lighthouse-live: ${BAD_ORIGIN}\n`);
    return 1;
  }
  const chromePath = process.env.CHROME_PATH ?? (await playwrightChromium());
  // The ubuntu runner blocks Chrome's sandbox; a developer machine keeps it.
  const noSandbox = process.platform === 'linux' && process.env.CI === 'true';
  return runLiveLighthouse(origin, {
    runPage: (url, reportPath) =>
      runLighthousePage(url, reportPath, { ...(chromePath === undefined ? {} : { chromePath }), noSandbox }),
    readReport: (file) => (existsSync(file) ? /** @type {unknown} */ (JSON.parse(readFileSync(file, 'utf8'))) : null),
    log: (line) => {
      process.stdout.write(`${line}\n`);
    },
    sleep: (ms) =>
      new Promise((resolve) => {
        setTimeout(resolve, ms);
      }),
    summary: (text) => {
      const file = process.env.GITHUB_STEP_SUMMARY;
      if (file !== undefined && file !== '') {
        appendFileSync(file, text);
      }
    },
  });
}

const invokedPath = process.argv[1];
if (invokedPath !== undefined && path.resolve(invokedPath) === fileURLToPath(import.meta.url)) {
  process.exitCode = await main(process.argv.slice(2));
}
