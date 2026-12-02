// @vitest-environment node
// D-28, D-29 (plan 11-36): the Lighthouse run scores the four real public pages (/, /products, /gallery, /contact) on the
// mobile profile, writes one report per page and prints the LCP of each. LCP stays report-only (D-29); every other
// limit still fails the run on any page.
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';
import { e2eConnection, LOCALDB_E2E_CONNECTION, REPO_ROOT } from './e2e.mjs';
import {
  executeSteps,
  LIGHTHOUSE_PAGES,
  LIGHTHOUSE_URL,
  LIGHTHOUSE_URLS,
  lighthouseExitStatus,
  ORIGIN,
  PAGE_PAUSE_MS,
  planSteps,
  REPORT_PATH,
  reportPathFor,
} from './lighthouse.mjs';

const artifacts = fileURLToPath(new URL('../../artifacts/lighthouse/', import.meta.url));

/** A Lighthouse result with the four categories at 1 and every metric inside its limit, plus the overrides. */
function report(lcp = 1500, overrides: { seo?: number; cls?: number } = {}): unknown {
  return {
    categories: {
      performance: { score: 1 },
      accessibility: { score: 1 },
      'best-practices': { score: 1 },
      seo: { score: overrides.seo ?? 1 },
    },
    audits: {
      'cumulative-layout-shift': { numericValue: overrides.cls ?? 0 },
      'largest-contentful-paint': { numericValue: lcp },
      'total-blocking-time': { numericValue: 40 },
    },
  };
}

function fakeDeps(options: { reports?: Record<string, unknown>; runStatus?: Record<string, number | number[]> } = {}) {
  const events: string[] = [];
  const deps = {
    run: (step: { name: string; args: readonly string[] }) => {
      const page = step.name === 'lighthouse' ? ` ${step.args[1] ?? ''}` : '';
      events.push(`run ${step.name}${page}`);
      const planned = options.runStatus?.[`${step.name}${page}`];
      return Array.isArray(planned) ? (planned.shift() ?? 0) : (planned ?? 0);
    },
    sleep: (ms: number) => {
      events.push(`sleep ${String(ms)}`);
      return Promise.resolve();
    },
    startHost: () => {
      events.push('start host');
      return Promise.resolve({
        stop: () => {
          events.push('stop host');
          return Promise.resolve();
        },
      });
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

/** CI sets the host's database itself (ci.yml "5 lighthouse"); these cases keep that database. GitHub sets CI=true. */
const CI_ENV = {
  CI: 'true',
  ConnectionStrings__Csps: 'Server=127.0.0.1,1433;Database=CSPS_Dev;Application Name=ci-marker',
};
/** A CI-style CSPS_E2E override with a marker that must never reach the log (CWE-532). */
const OVERRIDE = 'Server=127.0.0.1,1433;Database=CSPS_E2E;Application Name=never-printed-marker';

describe('the CSPS_E2E seed of a local run (lighthouse.mjs, 14 D-54)', () => {
  it('seeds CSPS_E2E on LocalDB first, then builds, then starts the host on that database', () => {
    const steps = planSteps({ portBusy: false, env: {} });

    expect(steps.slice(0, 3).map((step) => step.name)).toEqual(['seed', 'build', 'host']);
    expect(steps[0]).toEqual({
      kind: 'run',
      name: 'seed',
      command: 'dotnet',
      args: ['run', '--project', 'tools/Csps.DevSeed', '--', '--reset', '--database', 'CSPS_E2E'],
      cwd: REPO_ROOT,
    });
    expect(steps[2]).toMatchObject({
      kind: 'host',
      env: { ASPNETCORE_ENVIRONMENT: 'Development', ConnectionStrings__Csps: LOCALDB_E2E_CONNECTION },
    });
  });

  it('seeds and hosts the CSPS_E2E_CONNECTION override when it is set, like npm run e2e', () => {
    const env = { CSPS_E2E_CONNECTION: OVERRIDE };
    const steps = planSteps({ portBusy: false, env });

    expect(e2eConnection(env)).toBe(OVERRIDE);
    expect(steps[0]).toMatchObject({
      name: 'seed',
      args: ['run', '--project', 'tools/Csps.DevSeed', '--', '--reset', '--connection', OVERRIDE],
    });
    expect(steps[2]).toMatchObject({ kind: 'host', env: { ConnectionStrings__Csps: OVERRIDE } });
  });

  it('treats a blank ConnectionStrings__Csps as unset', () => {
    expect(planSteps({ portBusy: false, env: { ConnectionStrings__Csps: '  ' } })[0]?.name).toBe('seed');
  });

  it('keeps the inherited database when ConnectionStrings__Csps is already set (CI): no seed, no host connection', () => {
    const steps = planSteps({ portBusy: false, env: CI_ENV });

    expect(steps.some((step) => step.name === 'seed')).toBe(false);
    expect(steps[0]?.name).toBe('build');
    const host = steps.find((step) => step.kind === 'host');
    expect(host?.kind === 'host' ? host.env : undefined).toEqual({ ASPNETCORE_ENVIRONMENT: 'Development' });
  });

  it('ignores an inherited ConnectionStrings__Csps outside CI and still seeds and hosts CSPS_E2E (review WR-05)', () => {
    const steps = planSteps({ portBusy: false, env: { ConnectionStrings__Csps: CI_ENV.ConnectionStrings__Csps } });

    expect(steps.slice(0, 3).map((step) => step.name)).toEqual(['seed', 'build', 'host']);
    expect(steps[0]).toMatchObject({
      args: ['run', '--project', 'tools/Csps.DevSeed', '--', '--reset', '--database', 'CSPS_E2E'],
    });
    expect(steps[2]).toMatchObject({ kind: 'host', env: { ConnectionStrings__Csps: LOCALDB_E2E_CONNECTION } });
  });

  it('treats CI as set only for the exact value true', () => {
    const steps = planSteps({ portBusy: false, env: { ...CI_ENV, CI: '1' } });

    expect(steps[0]?.name).toBe('seed');
  });

  it.each([
    'Server=127.0.0.1,1433;Database=CSPS_Dev;Application Name=never-printed-marker',
    'Server=127.0.0.1,1433;Initial Catalog=CSPS_Dev;Application Name=never-printed-marker',
    'Server=127.0.0.1,1433;Application Name=never-printed-marker',
  ])('refuses a local override that does not name CSPS_E2E, and never prints it (%#)', async (connection) => {
    const steps = planSteps({ portBusy: false, env: { CSPS_E2E_CONNECTION: connection } });

    expect(steps.map((step) => step.name)).toEqual(['wrong-database']);
    const { events, deps } = fakeDeps();
    expect(await executeSteps(steps, deps)).toBe(1);
    expect(events).toHaveLength(1);
    expect(events[0]).toContain('CSPS_E2E');
    expect(events.join('\n')).not.toContain('never-printed-marker');
    expect(events.join('\n')).not.toContain('CSPS_Dev');
  });

  it('accepts a local override that names CSPS_E2E in any letter case', () => {
    const env = { CSPS_E2E_CONNECTION: 'Server=127.0.0.1,1433; database = csps_e2e ;Application Name=x' };

    expect(planSteps({ portBusy: false, env })[0]?.name).toBe('seed');
  });

  it('still only refuses when the port is busy', () => {
    expect(planSteps({ portBusy: true, env: {} }).map((step) => step.name)).toEqual(['port-busy']);
  });

  it('stops before the build with the seed exit code when the seed fails, and never prints the connection', async () => {
    const { events, deps } = fakeDeps({ runStatus: { seed: 3 } });

    expect(await executeSteps(planSteps({ portBusy: false, env: { CSPS_E2E_CONNECTION: OVERRIDE } }), deps)).toBe(3);

    expect(withoutLogs(events)).toEqual(['run seed']);
    expect(events).toContain('log lighthouse: seed failed with exit code 3.');
    expect(events.some((event) => event.includes('never-printed-marker'))).toBe(false);
  });

  it('seeds, builds and hosts in that order on a full local run, and no log line holds the connection', async () => {
    const { events, deps } = fakeDeps();

    expect(await executeSteps(planSteps({ portBusy: false, env: { CSPS_E2E_CONNECTION: OVERRIDE } }), deps)).toBe(0);

    expect(withoutLogs(events).slice(0, 3)).toEqual(['run seed', 'run build', 'start host']);
    expect(events.some((event) => event.includes('never-printed-marker'))).toBe(false);
  });
});

describe('the pages (lighthouse.mjs)', () => {
  it('scores the four public pages, Home first', () => {
    expect(LIGHTHOUSE_PAGES).toEqual(['/', '/products', '/gallery', '/contact']);
    expect(LIGHTHOUSE_URLS).toEqual([`${ORIGIN}/`, `${ORIGIN}/products`, `${ORIGIN}/gallery`, `${ORIGIN}/contact`]);
    expect(LIGHTHOUSE_URL).toBe(LIGHTHOUSE_URLS[0]);
  });

  it('writes one report file per page, the Home report keeping its old name', () => {
    expect(reportPathFor('/')).toBe(REPORT_PATH);
    expect(reportPathFor('/products')).toBe(`${artifacts}report-products.json`);
    expect(reportPathFor('/gallery')).toBe(`${artifacts}report-gallery.json`);
    expect(reportPathFor('/contact')).toBe(`${artifacts}report-contact.json`);
    expect(new Set(LIGHTHOUSE_PAGES.map((page) => reportPathFor(page))).size).toBe(4);
  });
});

describe('planSteps for four pages (lighthouse.mjs)', () => {
  it('builds once, starts the host once, runs lighthouse on each page, then asserts each page', () => {
    const steps = planSteps({ portBusy: false, env: CI_ENV });

    expect(steps.map((step) => step.name)).toEqual([
      'build',
      'host',
      'lighthouse',
      'lighthouse',
      'lighthouse',
      'lighthouse',
      'assert',
      'assert',
      'assert',
      'assert',
    ]);
  });

  it('gives each lighthouse step its page address and its own report, with the same mobile flags', () => {
    const lighthouse = planSteps({ portBusy: false, chromePath: 'C:/chrome/chrome.exe', env: CI_ENV }).filter(
      (step) => step.name === 'lighthouse',
    );

    expect(lighthouse).toHaveLength(4);
    for (const [index, step] of lighthouse.entries()) {
      const page = LIGHTHOUSE_PAGES[index];
      expect(step).toMatchObject({ kind: 'run', page, env: { CHROME_PATH: 'C:/chrome/chrome.exe' } });
      if (step.kind === 'run') {
        expect(step.args).toEqual([
          'node_modules/lighthouse/cli/index.js',
          LIGHTHOUSE_URLS[index],
          '--output=json',
          `--output-path=${reportPathFor(page ?? '/')}`,
          '--quiet',
          '--no-enable-error-reporting',
          '--form-factor=mobile',
          '--chrome-flags=--headless=new --ignore-certificate-errors',
        ]);
      }
    }
  });

  it('asserts the report of each page in order', () => {
    const asserts = planSteps({ portBusy: false, env: CI_ENV }).filter((step) => step.name === 'assert');

    expect(asserts).toEqual(
      LIGHTHOUSE_PAGES.map((page) => ({ kind: 'assert', name: 'assert', page, reportPath: reportPathFor(page) })),
    );
  });
});

describe('executeSteps for four pages (lighthouse.mjs)', () => {
  // Lighthouse answers NO_NAVSTART ("run it again") when a second Chrome starts within seconds of the first one closing.
  it('pauses 15 seconds between pages, never before the first or after the last', () => {
    expect(PAGE_PAUSE_MS).toBe(15_000);
  });

  it('runs every page on the one host, stops the host after the last page, then reads every report', async () => {
    const { events, deps } = fakeDeps();

    expect(await executeSteps(planSteps({ portBusy: false, env: CI_ENV }), deps)).toBe(0);

    expect(withoutLogs(events)).toEqual([
      'run build',
      'start host',
      `run lighthouse ${ORIGIN}/`,
      `sleep ${String(PAGE_PAUSE_MS)}`,
      `run lighthouse ${ORIGIN}/products`,
      `sleep ${String(PAGE_PAUSE_MS)}`,
      `run lighthouse ${ORIGIN}/gallery`,
      `sleep ${String(PAGE_PAUSE_MS)}`,
      `run lighthouse ${ORIGIN}/contact`,
      'stop host',
      'read report.json',
      'read report-products.json',
      'read report-gallery.json',
      'read report-contact.json',
    ]);
  });

  it('prints the LCP of every page, labelled with the page, and a one-line table', async () => {
    const { events, deps } = fakeDeps({
      reports: {
        'report.json': report(1812),
        'report-products.json': report(1904),
        'report-gallery.json': report(2110),
        'report-contact.json': report(1750),
      },
    });

    expect(await executeSteps(planSteps({ portBusy: false, env: CI_ENV }), deps)).toBe(0);

    expect(events).toContain('log lighthouse /: metric LCP (largest-contentful-paint): 1812 ms (needs < 2000 ms) ok');
    expect(events).toContain(
      'log lighthouse /gallery: metric LCP (largest-contentful-paint): 2110 ms (needs < 2000 ms) WAIVED',
    );
    expect(events).toContain(
      'log lighthouse: LCP by page (target 2000 ms, report only, D-29): / 1812 ms, /products 1904 ms, /gallery 2110 ms, /contact 1750 ms',
    );
  });

  it('passes when only a waived LCP misses, on any page (D-29)', async () => {
    const { deps } = fakeDeps({ reports: { 'report-contact.json': report(2500) } });

    expect(await executeSteps(planSteps({ portBusy: false, env: CI_ENV }), deps)).toBe(0);
  });

  it('fails when a non-LCP limit is missed on any page, and still prints every page', async () => {
    const { events, deps } = fakeDeps({ reports: { 'report-products.json': report(1500, { seo: 0.9 }) } });

    expect(await executeSteps(planSteps({ portBusy: false, env: CI_ENV }), deps)).toBe(1);

    expect(events).toContain('log lighthouse /products: category seo: score 0.9 is below 0.95');
    expect(events.filter((event) => event.startsWith('read '))).toHaveLength(4);
    expect(events.some((event) => event.startsWith('log lighthouse /contact: passed'))).toBe(true);
  });

  it('writes one heading per page to the run summary', async () => {
    const { deps } = fakeDeps();
    const written: string[] = [];

    await executeSteps(planSteps({ portBusy: false, env: CI_ENV }), {
      ...deps,
      summary: (text: string) => written.push(text),
    });

    const text = written.join('');
    for (const page of LIGHTHOUSE_PAGES) {
      expect(text).toContain(`### Lighthouse ${page}`);
    }
  });

  // Lighthouse answers NO_NAVSTART on some runs and says "run it again"; a page gets two more tries before the run fails.
  it('runs a failed page again after the pause, up to two more times, then stops the host and the run', async () => {
    const { events, deps } = fakeDeps({ runStatus: { [`lighthouse ${ORIGIN}/gallery`]: [2, 2, 2] } });

    expect(await executeSteps(planSteps({ portBusy: false, env: CI_ENV }), deps)).toBe(2);

    const pause = `sleep ${String(PAGE_PAUSE_MS)}`;
    expect(withoutLogs(events)).toEqual([
      'run build',
      'start host',
      `run lighthouse ${ORIGIN}/`,
      pause,
      `run lighthouse ${ORIGIN}/products`,
      pause,
      `run lighthouse ${ORIGIN}/gallery`,
      pause,
      `run lighthouse ${ORIGIN}/gallery`,
      pause,
      `run lighthouse ${ORIGIN}/gallery`,
      'stop host',
    ]);
    expect(events).toContain('log lighthouse /gallery: run 1 of 3 failed with exit code 2, running it again.');
    expect(events).toContain('log lighthouse: lighthouse /gallery failed with exit code 2.');
  });

  it('carries on when a page passes on its second try, and reads every report', async () => {
    const { events, deps } = fakeDeps({ runStatus: { [`lighthouse ${ORIGIN}/products`]: [1, 0] } });

    expect(await executeSteps(planSteps({ portBusy: false, env: CI_ENV }), deps)).toBe(0);

    expect(events.filter((event) => event === `run lighthouse ${ORIGIN}/products`)).toHaveLength(2);
    expect(events.filter((event) => event.startsWith('read '))).toHaveLength(4);
    expect(events).toContain('log lighthouse /products: run 1 of 3 failed with exit code 1, running it again.');
  });
});

// On Windows, chrome-launcher deletes Chrome's temp profile after Lighthouse has saved the report, and that delete can fail
// with EPERM (Chrome still holds a file), which exits 1 with a complete report on disk. The saved report is the real result.
describe('lighthouseExitStatus (lighthouse.mjs)', () => {
  it('keeps a clean exit', () => {
    expect(lighthouseExitStatus(0, null)).toBe(0);
  });

  it.each([1, 2])('accepts exit %s when the report was saved complete', (status) => {
    expect(lighthouseExitStatus(status, report())).toBe(0);
  });

  it.each([
    ['no report file', null],
    ['an empty report', {}],
    ['a report with no audits', { audits: {} }],
    ['a report with a runtime error', { ...(report() as object), runtimeError: { code: 'NO_NAVSTART' } }],
  ])('keeps the failing exit when there is %s', (_name, saved) => {
    expect(lighthouseExitStatus(1, saved)).toBe(1);
  });
});
