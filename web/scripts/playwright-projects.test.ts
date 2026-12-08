// @vitest-environment node
// Pins which Playwright project runs the staff worker spec (pwa.spec.ts) and that it is the only project started with
// the certificate switch (14 D-162). The shared use keeps the worker blocked for every other spec (14 D-41).
import { describe, expect, it } from 'vitest';
import config from '../playwright.config.ts';

const WORKER_SPEC = '**/pwa.spec.ts';
const SWITCH = '--ignore-certificate-errors';

/** Turns a testMatch or testIgnore value into a list of strings. */
function patterns(value: unknown): string[] {
  if (value === undefined) return [];
  const list = Array.isArray(value) ? (value as unknown[]) : [value];
  return list.map((item) => (item instanceof RegExp ? item.source : String(item)));
}

const projects = config.projects ?? [];
const withSwitch = projects.filter((project) => {
  const args = (project.use?.launchOptions as { args?: string[] } | undefined)?.args ?? [];
  return args.includes(SWITCH);
});
const worker = projects.find((project) => project.name === 'chromium-service-worker');

describe('the worker spec project', () => {
  it('is the only project started with the certificate switch', () => {
    expect(withSwitch.map((project) => project.name)).toEqual(['chromium-service-worker']);
  });

  it('is desktop Chromium and its launch arguments are only the certificate switch', () => {
    expect(worker?.use?.defaultBrowserType).toBe('chromium');
    expect(worker?.use?.isMobile).not.toBe(true);
    expect((worker?.use?.launchOptions as { args?: string[] } | undefined)?.args).toEqual([SWITCH]);
  });

  it('runs only pwa.spec.ts', () => {
    expect(patterns(worker?.testMatch)).toEqual([WORKER_SPEC]);
  });

  it('is the only project that runs pwa.spec.ts', () => {
    const others = projects.filter((project) => project.name !== 'chromium-service-worker');
    expect(others.length).toBeGreaterThan(0);
    for (const project of others) {
      const ignored = patterns(project.testIgnore).includes(WORKER_SPEC);
      const match = patterns(project.testMatch);
      const outsideMatch = match.length > 0 && !match.includes(WORKER_SPEC);
      expect(ignored || outsideMatch, `${project.name ?? 'unnamed'} must leave pwa.spec.ts out`).toBe(true);
    }
  });

  it('leaves the shared use blocking the worker, without launch options', () => {
    expect(config.use?.serviceWorkers).toBe('block');
    expect(config.use?.ignoreHTTPSErrors).toBe(true);
    expect(config.use).not.toHaveProperty('launchOptions');
  });
});
