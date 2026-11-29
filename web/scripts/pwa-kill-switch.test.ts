// @vitest-environment node
// Plan 14-21, T-14-41 (review IN-08): builds a tiny app with the real worker options and reads the sw.js the plugin writes.
// The kill switch must give a worker that unregisters itself and clears its caches, with no precache list, so a plugin
// update that changes this fails here and not in an emergency. The flag is passed to pwaOptions, never set on the process.
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { build } from 'vite';
import { VitePWA } from 'vite-plugin-pwa';
import { afterAll, describe, expect, it } from 'vitest';
import { pwaOptions, SELF_DESTROY_VARIABLE } from './pwa-config.ts';

const roots: string[] = [];

/** Builds a one-page app in e2e mode into a temp folder and returns the text of its sw.js. */
async function buildWorker(env: Record<string, string>): Promise<string> {
  const root = mkdtempSync(join(tmpdir(), 'csps-pwa-kill-'));
  roots.push(root);
  writeFileSync(
    join(root, 'index.html'),
    '<!doctype html><html><head><title>t</title></head><body><script type="module" src="/main.js"></script></body></html>',
  );
  writeFileSync(join(root, 'main.js'), 'document.body.dataset.ready = "yes";\n');
  const outDir = join(root, 'dist');
  mkdirSync(outDir);
  await build({
    configFile: false,
    root,
    mode: 'e2e',
    logLevel: 'silent',
    plugins: [VitePWA(pwaOptions('e2e', outDir, env))],
    build: { outDir, emptyOutDir: true },
  });
  return readFileSync(join(outDir, 'sw.js'), 'utf8');
}

afterAll(() => {
  for (const root of roots) {
    rmSync(root, { recursive: true, force: true });
  }
});

describe('the kill switch build (CSPS_PWA_SELF_DESTROY)', () => {
  it('writes a worker that removes itself and its caches, with no precache list', async () => {
    const worker = await buildWorker({ [SELF_DESTROY_VARIABLE]: 'true' });

    expect(worker).not.toContain('precacheAndRoute');
    expect(worker).toContain('unregister');
    expect(worker).toMatch(/caches\.keys\(\)/);
    expect(worker).toMatch(/caches\.delete\(/);
  }, 60_000);

  it('writes the normal precaching worker without it, so the test can tell the two apart', async () => {
    const worker = await buildWorker({});

    expect(worker).toContain('precacheAndRoute');
    expect(worker).not.toContain('unregister');
  }, 60_000);
});
