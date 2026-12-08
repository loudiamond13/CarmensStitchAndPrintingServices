// @vitest-environment node
// Pins that a test may run longer than its waits: findBy and waitFor may each take the full wait on a busy runner, and a
// test that makes a few of them must not be cut off by the test limit first (14 D-166).
import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

function setting(file: string, pattern: RegExp): number {
  const match = pattern.exec(readFileSync(new URL(file, import.meta.url), 'utf8'));
  return match ? Number(match[1]) : Number.NaN;
}

const wait = setting('../src/test/setup.ts', /asyncUtilTimeout:\s*(\d+)/);
const limit = setting('../vitest.config.ts', /testTimeout:\s*(\d+)/);

describe('Vitest timeouts', () => {
  it('sets the wait for findBy and waitFor', () => {
    expect(wait).toBeGreaterThan(0);
  });

  it('gives each test room for three full waits', () => {
    expect(limit).toBeGreaterThanOrEqual(wait * 3);
  });
});
