// @vitest-environment node
// 14 D-13 (plan 14-13): post-build proof of what the worker precaches and which routes it has. It reads the e2e build
// (`npm --prefix web run build:e2e`, git-ignored .e2e-dist) and never builds anything itself.
import { createHash } from 'node:crypto';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';
import { evaluateBudgets, type BudgetGraph } from './budget.ts';

const buildDirectory = fileURLToPath(new URL('../.e2e-dist/', import.meta.url));
const swPath = join(buildDirectory, 'sw.js');
const missing = `${swPath} is missing: run "npm --prefix web run build:e2e" first.`;

const graphPath = fileURLToPath(new URL('../../artifacts/budget/graph.e2e.json', import.meta.url));
const missingGraph = `${graphPath} is missing: run "npm --prefix web run build:e2e" first.`;

const readSw = (): string => (existsSync(swPath) ? readFileSync(swPath, 'utf8') : '');

/** The precache entries as `[url, revision]`, read from the `precacheAndRoute([...])` call. */
function precacheEntries(source: string): { url: string; revision: string | null }[] {
  const call = /precacheAndRoute\(\s*(\[[\s\S]*?\])\s*,/.exec(source);
  if (call?.[1] === undefined) {
    return [];
  }
  const entries = [...call[1].matchAll(/\{\s*url:\s*"([^"]+)"\s*,\s*revision:\s*(null|"[^"]*")\s*\}/g)];
  return entries.map((entry) => ({
    url: entry[1] ?? '',
    revision: entry[2] === 'null' ? null : (entry[2] ?? '').slice(1, -1),
  }));
}

describe('the Workbox code that ships is credited (Pitfall 9)', () => {
  it('has a THIRD-PARTY-NOTICES.txt entry for every workbox package the runtime file carries', () => {
    const files = existsSync(buildDirectory)
      ? readdirSync(buildDirectory).filter((name) => /^workbox-.*\.js$/.test(name))
      : [];
    expect(files, missing).toHaveLength(1);
    const runtime = readFileSync(join(buildDirectory, files[0] ?? ''), 'utf8');
    const shipped = [
      ...new Set([...runtime.matchAll(/workbox:([a-z-]+):\d/g)].map((match) => `workbox-${match[1] ?? ''}`)),
    ];
    expect(shipped.length).toBeGreaterThan(0);
    const notices = readFileSync(fileURLToPath(new URL('../THIRD-PARTY-NOTICES.txt', import.meta.url)), 'utf8');
    for (const name of shipped) {
      expect(notices, `${name} ships in the worker but is not in THIRD-PARTY-NOTICES.txt`).toMatch(
        new RegExp(`\\n${name}@\\d`),
      );
    }
  });
});

describe('the e2e build worker (sw.js)', () => {
  it('exists', () => {
    expect(existsSync(swPath), missing).toBe(true);
  });

  it('precaches only /assets scripts, styles and fonts, the mark, the app icons and the admin shell', () => {
    const urls = precacheEntries(readSw()).map((entry) => entry.url.replace(/^\//, ''));
    expect(urls.length, missing).toBeGreaterThan(0);
    const allowed = [/^assets\/[^/]+\.(js|css|woff2)$/, /^mark\.svg$/, /^pwa\/[^/]+\.png$/, /^admin\/app-shell$/];
    const rejected = urls.filter((url) => !allowed.some((pattern) => pattern.test(url)));
    expect(rejected).toEqual([]);
    expect(urls).toContain('admin/app-shell');
    expect(urls).toContain('mark.svg');
    expect(urls.some((url) => url.startsWith('pwa/'))).toBe(true);
    expect(urls.some((url) => url.endsWith('.woff2'))).toBe(true);
    expect(urls.some((url) => url.endsWith('.css'))).toBe(true);
  });

  it('does not precache index.html or any Brotli twin', () => {
    const urls = precacheEntries(readSw()).map((entry) => entry.url);
    expect(urls.length, missing).toBeGreaterThan(0);
    expect(urls.filter((url) => url.includes('index.html') || url.endsWith('.br'))).toEqual([]);
  });

  it('gives the admin shell the SHA-256 of the built index.html as its revision', () => {
    const shell = precacheEntries(readSw()).find((entry) => entry.url === '/admin/app-shell');
    const indexPath = join(buildDirectory, 'index.html');
    expect(shell, missing).toBeDefined();
    expect(existsSync(indexPath)).toBe(true);
    const expected = createHash('sha256').update(readFileSync(indexPath)).digest('hex');
    expect(shell?.revision).toBe(expected);
  });

  it('has one route, NetworkOnly navigations under /admin with the shell as the network-error fallback', () => {
    const source = readSw();
    expect(source, missing).not.toBe('');
    // Workbox adds its own precache route inside precacheAndRoute; the generated file has exactly one registerRoute.
    expect(source.match(/registerRoute\(/g)).toHaveLength(1);
    expect(source).toContain('NetworkOnly');
    expect(source).toContain('PrecacheFallbackPlugin');
    expect(source).toContain('fallbackURL:"/admin/app-shell"');
    expect(source).toContain('"/admin"');
    expect(source).toContain('cleanupOutdatedCaches');
    expect(source).not.toContain('NavigationRoute');
    expect(source).not.toContain('StaleWhileRevalidate');
    expect(source).not.toContain('CacheFirst');
    expect(source).not.toContain('NetworkFirst');
  });

  it('contains no /api text at all (D-13)', () => {
    const source = readSw();
    expect(source, missing).not.toBe('');
    expect(source).not.toContain('/api');
  });

  it('imports its Workbox runtime from a workbox-*.js file next to it that also never mentions /api', () => {
    const files = existsSync(buildDirectory)
      ? readdirSync(buildDirectory).filter((name) => /^workbox-.*\.js$/.test(name))
      : [];
    expect(files, missing).toHaveLength(1);
    for (const file of files) {
      expect(readFileSync(join(buildDirectory, file), 'utf8')).not.toContain('/api/');
    }
  });
});

// 14 D-12, review WR-02: the public-chunk ban on worker code, shown against the module ids the real build reports. The
// e2e build writes its chunk graph (vite-budget-plugin.ts); nothing here builds anything.
describe('the e2e build keeps the worker page code out of public chunks (14 D-12)', () => {
  const readGraph = (): BudgetGraph =>
    existsSync(graphPath) ? (JSON.parse(readFileSync(graphPath, 'utf8')) as BudgetGraph) : { chunks: [], assets: [] };
  const isRegister = (id: string): boolean => id.includes('pwa-register');
  const isWorkboxWindow = (id: string): boolean => id.startsWith('node_modules/workbox-window/');

  /** The ids the build reported for the register module and for workbox-window, as the build wrote them. */
  const workerIds = (graph: BudgetGraph): string[] =>
    graph.chunks.flatMap((chunk) => chunk.moduleIds.filter((id) => isRegister(id) || isWorkboxWindow(id)));

  it('reports the register module and workbox-window, each in a lazy chunk of its own', () => {
    const graph = readGraph();
    expect(graph.chunks.length, missingGraph).toBeGreaterThan(0);
    const ids = workerIds(graph);
    expect(
      ids.some((id) => isRegister(id)),
      'the register module is not in the build',
    ).toBe(true);
    expect(
      ids.some((id) => isWorkboxWindow(id)),
      'workbox-window is not in the build',
    ).toBe(true);
    for (const chunk of graph.chunks.filter((candidate) =>
      candidate.moduleIds.some((id) => workerIds(graph).includes(id)),
    )) {
      expect(chunk.isEntry, `${chunk.fileName} must not be an entry`).toBe(false);
      expect(chunk.isDynamicEntry, `${chunk.fileName} must load on demand`).toBe(true);
    }
  });

  it('passes the budget rules as built: no public page loads a chunk that holds worker page code', () => {
    const graph = readGraph();
    expect(graph.chunks.length, missingGraph).toBeGreaterThan(0);
    const report = evaluateBudgets(graph, { build: 'dev-routes' });
    expect(report.errors.filter((error) => error.includes('14 D-12'))).toEqual([]);
  });

  it('fails the same graph once the real register module id, or workbox-window, sits in the public entry chunk', () => {
    const graph = readGraph();
    expect(graph.chunks.length, missingGraph).toBeGreaterThan(0);
    const entry = graph.chunks.find((chunk) => chunk.isEntry);
    expect(entry, 'the build has no entry chunk').toBeDefined();
    for (const matches of [isRegister, isWorkboxWindow]) {
      const id = workerIds(graph).find(matches);
      expect(id, `no real id matches ${matches.name}`).toBeDefined();
      const tampered: BudgetGraph = {
        ...graph,
        chunks: graph.chunks.map((chunk) =>
          chunk === entry ? { ...chunk, moduleIds: [...chunk.moduleIds, id ?? ''] } : chunk,
        ),
      };
      const report = evaluateBudgets(tampered, { build: 'dev-routes' });
      expect(report.ok).toBe(false);
      expect(
        report.errors.some((error) => error.includes(id ?? '') && error.includes('14 D-12')),
        `no rule named ${id ?? ''}: ${report.errors.join(' | ')}`,
      ).toBe(true);
    }
  });
});
