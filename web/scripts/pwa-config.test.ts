// @vitest-environment node
// 14 D-11, D-12, D-13, D-42 (plan 14-13): the staff worker options. The worker precaches static files and one admin
// shell URL, has one NetworkOnly navigation route under /admin, and never mentions /api.
import { createHash } from 'node:crypto';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { describe, expect, it } from 'vitest';
import { ADMIN_SHELL_URL, PWA_MODES, pwaOptions } from './pwa-config.ts';

const outDir = '.e2e-dist';

describe('pwaOptions for the shipped builds', () => {
  const options = pwaOptions('production', outDir);

  it('generates the worker, asks before updating and writes no registration or manifest link', () => {
    expect(options.strategies).toBe('generateSW');
    expect(options.registerType).toBe('prompt');
    expect(options.injectRegister).toBe(false);
    expect(options.manifest).toBe(false);
  });

  it('scopes the worker to /admin without a trailing slash so the dashboard is inside it (D-42)', () => {
    expect(options.scope).toBe('/admin');
  });

  it('is enabled', () => {
    expect(options.disable).not.toBe(true);
  });

  it('turns off the default navigate fallback and ignores index.html and the Brotli twins', () => {
    expect(options.workbox?.navigateFallback).toBeNull();
    expect(options.workbox?.globIgnores).toEqual(expect.arrayContaining(['index.html', '**/*.br']));
  });

  it('precaches only scripts, styles, fonts, the mark and the app icons', () => {
    expect(options.workbox?.globPatterns).toEqual(['assets/**/*.{js,css,woff2}', 'mark.svg', 'pwa/*.png']);
  });

  it('has exactly one runtime route: NetworkOnly navigations under /admin that fall back to the shell', () => {
    const routes = options.workbox?.runtimeCaching ?? [];
    expect(routes).toHaveLength(1);
    const route = routes[0];
    expect(route?.handler).toBe('NetworkOnly');
    expect(route?.options?.precacheFallback?.fallbackURL).toBe(ADMIN_SHELL_URL);
    expect(ADMIN_SHELL_URL).toBe('/admin/app-shell');
  });

  it('matches navigations under /admin and nothing else', () => {
    const pattern = options.workbox?.runtimeCaching?.[0]?.urlPattern;
    expect(typeof pattern).toBe('function');
    const matches = (mode: string, path: string): boolean =>
      (pattern as (context: { request: { mode: string }; url: URL }) => boolean)({
        request: { mode },
        url: new URL(`https://example.test${path}`),
      });
    expect(matches('navigate', '/admin')).toBe(true);
    expect(matches('navigate', '/admin/orders')).toBe(true);
    expect(matches('navigate', '/')).toBe(false);
    expect(matches('navigate', '/products')).toBe(false);
    expect(matches('cors', '/admin/orders')).toBe(false);
    expect(matches('cors', '/api/v1/orders')).toBe(false);
    expect(matches('navigate', '/api/v1/orders')).toBe(false);
  });

  it('never names /api in any option (D-13)', () => {
    expect(
      JSON.stringify(options, (_key, value: unknown) => (typeof value === 'function' ? String(value) : value)),
    ).not.toContain('/api');
  });

  it('cleans up outdated caches and has no runtime cache that stores responses', () => {
    expect(options.workbox?.cleanupOutdatedCaches).toBe(true);
    expect(options.workbox?.runtimeCaching?.every((route) => route.handler === 'NetworkOnly')).toBe(true);
  });

  it('adds the admin shell to the precache list with the SHA-256 of the built index.html', async () => {
    const directory = mkdtempSync(join(tmpdir(), 'csps-pwa-'));
    try {
      const html = '<!doctype html><title>shell</title>';
      writeFileSync(join(directory, 'index.html'), html);
      const transforms = pwaOptions('production', directory).workbox?.manifestTransforms ?? [];
      expect(transforms).toHaveLength(1);
      const result = await transforms[0]?.([{ url: 'assets/a.js', revision: null, size: 1 }]);
      expect(result?.manifest).toEqual([
        { url: 'assets/a.js', revision: null, size: 1 },
        { url: ADMIN_SHELL_URL, revision: createHash('sha256').update(html).digest('hex'), size: html.length },
      ]);
    } finally {
      rmSync(directory, { recursive: true, force: true });
    }
  });
});

describe('pwaOptions per mode (D-42)', () => {
  it.each(['production', 'e2e', 'budget'])('is on for %s', (mode) => {
    expect(PWA_MODES).toContain(mode);
    expect(pwaOptions(mode, outDir).disable).not.toBe(true);
  });

  it.each(['development', 'test', 'parity'])('is off for %s', (mode) => {
    expect(PWA_MODES).not.toContain(mode);
    expect(pwaOptions(mode, outDir).disable).toBe(true);
  });
});
