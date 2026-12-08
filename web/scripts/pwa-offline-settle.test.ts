// @vitest-environment node
// Pins that the worker spec lets the page's requests finish before it cuts the signal, so a photo still downloading is not
// cut off and counted as a failed request (14 D-165).
import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

const lines = readFileSync(new URL('../e2e/pwa.spec.ts', import.meta.url), 'utf8').split(/\r?\n/);
const offline = lines.flatMap((line, index) => (line.includes('setOffline(true)') ? [index] : []));

describe('cutting the signal in pwa.spec.ts', () => {
  it('happens in the spec', () => {
    expect(offline.length).toBeGreaterThan(0);
  });

  it('always comes right after a wait for the network to go quiet', () => {
    const unsettled = offline.filter(
      (index) => lines[index - 1]?.trim() !== "await page.waitForLoadState('networkidle');",
    );
    expect(unsettled.map((index) => `pwa.spec.ts:${String(index + 1)}`)).toEqual([]);
  });
});
