// @vitest-environment node
// 14 D-05, D-44 (plan 14-20): the live audit scores the seven public pages of a given origin on the mobile profile, with the
// same limits as the CI gate (every category 0.95 or more; LCP report-only per 11 D-29), and never starts a host. Every case
// uses fake dependencies on a fake origin, so no request leaves the machine and no browser starts.
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';
import { lighthouseArgs, PAGE_PAUSE_MS, PAGE_RETRIES, runLighthousePage } from './lighthouse.mjs';
import { LIVE_PAGES, liveReportPath, liveUrl, originFromArgs, runLiveLighthouse } from './lighthouse-live.mjs';

const ORIGIN = 'https://example.test';
const artifacts = fileURLToPath(new URL('../../artifacts/lighthouse-live/', import.meta.url));

/** A Lighthouse result with the four categories at 1 and every metric inside its limit, plus the overrides. */
function report(lcp = 1500, overrides: { seo?: number; performance?: number } = {}): unknown {
  return {
    categories: {
      performance: { score: overrides.performance ?? 1 },
      accessibility: { score: 1 },
      'best-practices': { score: 1 },
      seo: { score: overrides.seo ?? 1 },
    },
    audits: {
      'cumulative-layout-shift': { numericValue: 0 },
      'largest-contentful-paint': { numericValue: lcp },
      'total-blocking-time': { numericValue: 40 },
    },
  };
}

function fakeDeps(options: { reports?: Record<string, unknown>; runStatus?: Record<string, number | number[]> } = {}) {
  const events: string[] = [];
  const deps = {
    runPage: (url: string, reportPath: string) => {
      events.push(`run ${url} -> ${reportPath.replace(artifacts, '')}`);
      const planned = options.runStatus?.[url];
      return Array.isArray(planned) ? (planned.shift() ?? 0) : (planned ?? 0);
    },
    sleep: (ms: number) => {
      events.push(`sleep ${String(ms)}`);
      return Promise.resolve();
    },
    readReport: (file: string) => {
      events.push(`read ${file.replace(artifacts, '')}`);
      return options.reports?.[file.replace(artifacts, '')] ?? report();
    },
    log: (line: string) => {
      events.push(`log ${line}`);
    },
  };
  return { events, deps };
}

const withoutLogs = (events: readonly string[]) => events.filter((event) => !event.startsWith('log '));

describe('the pages (lighthouse-live.mjs)', () => {
  it('lists exactly the seven public pages, Home first', () => {
    expect(LIVE_PAGES).toEqual(['/', '/products', '/gallery', '/contact', '/privacy', '/terms', '/accessibility']);
  });

  it('puts every report in artifacts/lighthouse-live, the Home report as report.json', () => {
    expect(liveReportPath('/')).toBe(`${artifacts}report.json`);
    expect(liveReportPath('/accessibility')).toBe(`${artifacts}report-accessibility.json`);
    expect(new Set(LIVE_PAGES.map((page) => liveReportPath(page))).size).toBe(7);
  });

  it('joins the origin and the page', () => {
    expect(liveUrl(ORIGIN, '/')).toBe(`${ORIGIN}/`);
    expect(liveUrl(ORIGIN, '/privacy')).toBe(`${ORIGIN}/privacy`);
  });

  it('reads --origin like the live checks do', () => {
    expect(originFromArgs(['--origin', ORIGIN])).toBe(ORIGIN);
    expect(originFromArgs(['--origin', 'http://example.test'])).toBeNull();
    expect(originFromArgs([])).toBeNull();
  });
});

describe('runLiveLighthouse (lighthouse-live.mjs)', () => {
  it('runs one report per page on the given origin, pausing between pages, then reads every report', async () => {
    const { events, deps } = fakeDeps();

    expect(await runLiveLighthouse(ORIGIN, deps)).toBe(0);

    const pause = `sleep ${String(PAGE_PAUSE_MS)}`;
    expect(withoutLogs(events)).toEqual([
      `run ${ORIGIN}/ -> report.json`,
      pause,
      `run ${ORIGIN}/products -> report-products.json`,
      pause,
      `run ${ORIGIN}/gallery -> report-gallery.json`,
      pause,
      `run ${ORIGIN}/contact -> report-contact.json`,
      pause,
      `run ${ORIGIN}/privacy -> report-privacy.json`,
      pause,
      `run ${ORIGIN}/terms -> report-terms.json`,
      pause,
      `run ${ORIGIN}/accessibility -> report-accessibility.json`,
      'read report.json',
      'read report-products.json',
      'read report-gallery.json',
      'read report-contact.json',
      'read report-privacy.json',
      'read report-terms.json',
      'read report-accessibility.json',
    ]);
  });

  it('fails when any page misses a category, and still prints every page', async () => {
    const { events, deps } = fakeDeps({ reports: { 'report-terms.json': report(1500, { seo: 0.9 }) } });

    expect(await runLiveLighthouse(ORIGIN, deps)).toBe(1);

    expect(events).toContain('log lighthouse /terms: category seo: score 0.9 is below 0.95');
    expect(events.filter((event) => event.startsWith('read '))).toHaveLength(7);
    expect(events.some((event) => event.startsWith('log lighthouse /accessibility: passed'))).toBe(true);
  });

  it('uses the CI limit: 0.95 passes and 0.949 fails', async () => {
    expect(
      await runLiveLighthouse(ORIGIN, fakeDeps({ reports: { 'report.json': report(1500, { seo: 0.95 }) } }).deps),
    ).toBe(0);
    expect(
      await runLiveLighthouse(ORIGIN, fakeDeps({ reports: { 'report.json': report(1500, { seo: 0.949 }) } }).deps),
    ).toBe(1);
  });

  it('passes when only the waived Performance score misses (14 D-133)', async () => {
    expect(
      await runLiveLighthouse(
        ORIGIN,
        fakeDeps({ reports: { 'report.json': report(1500, { performance: 0.92 }) } }).deps,
      ),
    ).toBe(0);
  });

  it('passes when only a waived LCP misses, on any page (11 D-29)', async () => {
    const { events, deps } = fakeDeps({ reports: { 'report-gallery.json': report(2600) } });

    expect(await runLiveLighthouse(ORIGIN, deps)).toBe(0);

    expect(events).toContain(
      'log lighthouse /gallery: metric LCP (largest-contentful-paint): 2600 ms (needs < 2000 ms) WAIVED',
    );
    expect(events.some((event) => event.startsWith('log lighthouse: LCP by page (target 2000 ms, report only'))).toBe(
      true,
    );
  });

  it('runs a failed page again after the pause, then carries on with the next page and fails at the end', async () => {
    const { events, deps } = fakeDeps({ runStatus: { [`${ORIGIN}/gallery`]: [2, 2, 2] } });

    expect(await runLiveLighthouse(ORIGIN, deps)).toBe(1);

    expect(events.filter((event) => event === `run ${ORIGIN}/gallery -> report-gallery.json`)).toHaveLength(
      PAGE_RETRIES + 1,
    );
    expect(events).toContain('log lighthouse /gallery: run 1 of 3 failed with exit code 2, running it again.');
    expect(events).toContain('log lighthouse /gallery: no report after 3 runs, so the page counts as failed.');
    expect(events).not.toContain('read report-gallery.json');
    expect(events).toContain(`run ${ORIGIN}/accessibility -> report-accessibility.json`);
    expect(events.filter((event) => event.startsWith('read '))).toHaveLength(6);
  });

  it('carries on when a page passes on its second try', async () => {
    const { events, deps } = fakeDeps({ runStatus: { [`${ORIGIN}/products`]: [1, 0] } });

    expect(await runLiveLighthouse(ORIGIN, deps)).toBe(0);

    expect(events.filter((event) => event.startsWith('read '))).toHaveLength(7);
  });

  it('writes one heading per page to the run summary', async () => {
    const { deps } = fakeDeps();
    const written: string[] = [];

    await runLiveLighthouse(ORIGIN, { ...deps, summary: (text: string) => written.push(text) });

    for (const page of LIVE_PAGES) {
      expect(written.join('')).toContain(`### Lighthouse ${page}`);
    }
  });

  it('never prints the origin', async () => {
    const { events, deps } = fakeDeps({ reports: { 'report-terms.json': report(1500, { seo: 0.9 }) } });

    await runLiveLighthouse(ORIGIN, deps);

    expect(events.filter((event) => event.startsWith('log ')).join('\n')).not.toContain('example.test');
  });
});

describe('lighthouseArgs and runLighthousePage (lighthouse.mjs, shared by the CI run and the live run)', () => {
  it('keeps the CI flags: mobile, headless, certificate errors ignored on the local host', () => {
    expect(
      lighthouseArgs('https://localhost:5199/', '/r.json', { ignoreCertificateErrors: true, noSandbox: false }),
    ).toEqual([
      'node_modules/lighthouse/cli/index.js',
      'https://localhost:5199/',
      '--output=json',
      '--output-path=/r.json',
      '--quiet',
      '--no-enable-error-reporting',
      '--form-factor=mobile',
      '--chrome-flags=--headless=new --ignore-certificate-errors',
    ]);
  });

  it('adds the no-sandbox flag for the CI runner', () => {
    expect(
      lighthouseArgs('https://localhost:5199/', '/r.json', { ignoreCertificateErrors: true, noSandbox: true }).at(-1),
    ).toBe('--chrome-flags=--headless=new --ignore-certificate-errors --no-sandbox');
  });

  it('runs one page with no certificate bypass, the browser path on the child only, and a clean report folder', () => {
    const calls: { command: string; args: readonly string[]; env: Record<string, string | undefined> }[] = [];
    const prepared: string[] = [];
    const io = {
      spawn: (command: string, args: readonly string[], options: { env: Record<string, string | undefined> }) => {
        calls.push({ command, args, env: options.env });
        return { status: 0 };
      },
      readSaved: () => null,
      prepare: (file: string) => prepared.push(file),
      write: () => undefined,
    };

    const status = runLighthousePage(`${ORIGIN}/privacy`, '/out/report-privacy.json', {
      chromePath: '/browser/chrome',
      noSandbox: true,
      io,
    });

    expect(status).toBe(0);
    expect(prepared).toEqual(['/out/report-privacy.json']);
    expect(calls).toHaveLength(1);
    expect(calls[0]?.args).toEqual(
      lighthouseArgs(`${ORIGIN}/privacy`, '/out/report-privacy.json', {
        ignoreCertificateErrors: false,
        noSandbox: true,
      }),
    );
    expect(calls[0]?.args.at(-1)).toBe('--chrome-flags=--headless=new --no-sandbox');
    expect(calls[0]?.env.CHROME_PATH).toBe('/browser/chrome');
  });

  it('counts a failing exit as a pass when the saved report is complete (Chrome temp folder EPERM)', () => {
    const io = {
      spawn: () => ({ status: 1 }),
      readSaved: () => report(),
      prepare: () => undefined,
      write: () => undefined,
    };

    expect(runLighthousePage(`${ORIGIN}/`, '/out/report.json', { io })).toBe(0);
  });

  it('keeps the failing exit when there is no saved report', () => {
    const io = {
      spawn: () => ({ status: 1 }),
      readSaved: () => null,
      prepare: () => undefined,
      write: () => undefined,
    };

    expect(runLighthousePage(`${ORIGIN}/`, '/out/report.json', { io })).toBe(1);
  });
});
