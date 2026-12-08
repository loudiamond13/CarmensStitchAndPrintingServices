// The staff worker options as plain data (plan 14-13; 14 D-11, D-12, D-13, D-42). vite.config.ts feeds them to vite-plugin-pwa.
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import type { VitePWAOptions } from 'vite-plugin-pwa';

/** The one URL the worker precaches for the admin app shell. No page links to it; every /admin/* path gets the shell. */
export const ADMIN_SHELL_URL = '/admin/app-shell';

/** The builds that carry the worker. Development, test and parity builds do not (14 D-42). */
export const PWA_MODES: readonly string[] = ['production', 'e2e', 'budget'];

type WorkboxOptions = NonNullable<VitePWAOptions['workbox']>;
type ManifestTransforms = NonNullable<WorkboxOptions['manifestTransforms']>;

/**
 * Adds the admin shell to the precache list. Its revision is the SHA-256 of the built index.html, so a new build always
 * gives the shell a new revision. index.html itself is never precached: the server hides it from static files.
 */
const adminShellTransform = (outDir: string): ManifestTransforms[number] => {
  return (entries) => {
    const indexHtml = readFileSync(join(outDir, 'index.html'));
    const revision = createHash('sha256').update(indexHtml).digest('hex');
    return { manifest: [...entries, { url: ADMIN_SHELL_URL, revision, size: indexHtml.length }], warnings: [] };
  };
};

/** The build variable that turns the staff worker off on every device that loads the new build (plan 14-21, T-14-41). */
export const SELF_DESTROY_VARIABLE = 'CSPS_PWA_SELF_DESTROY';

/**
 * `outDir` is the folder the build writes to (the shell's index.html is read from it). `env` is the build's environment,
 * read when called; only the exact value `true` of CSPS_PWA_SELF_DESTROY builds a worker that removes itself and its caches.
 */
export function pwaOptions(
  mode: string,
  outDir: string,
  env: Readonly<Record<string, string | undefined>> = process.env,
): Partial<VitePWAOptions> {
  return {
    disable: !PWA_MODES.includes(mode),
    selfDestroying: env[SELF_DESTROY_VARIABLE] === 'true',
    strategies: 'generateSW',
    // 14 D-14: the app asks before updating; nothing reloads by itself.
    registerType: 'prompt',
    // SPEC-DEVIATION: 14 D-42 injectRegister false, not the deprecated null. Registration comes from bundled admin code only.
    injectRegister: false,
    // SPEC-DEVIATION: 14 D-42 manifest false. A committed web/public/manifest.webmanifest is linked by the server for
    // /admin pages only; with a manifest the plugin would add a link to every public page.
    manifest: false,
    // SPEC-DEVIATION: 14 D-42 scope /admin, not /admin/, so the dashboard route /admin is inside the worker's scope.
    scope: '/admin',
    workbox: {
      mode: 'production',
      sourcemap: false,
      cleanupOutdatedCaches: true,
      // 14 D-13: the plugin default is index.html, which the server never serves raw and which would stop the install.
      navigateFallback: null,
      // 14 D-13: static build files only. Never an /api or signed-in page.
      globPatterns: ['assets/**/*.{js,css,woff2}', 'mark.svg', 'pwa/*.png'],
      globIgnores: ['**/*.br', 'index.html'],
      // Every file under assets/ carries a content hash in its name, so it needs no cache-busting revision.
      dontCacheBustURLsMatching: /^assets\//,
      manifestTransforms: [adminShellTransform(outDir)],
      // 14 D-13: the only route. Navigations under /admin go to the network; if it fails, the precached shell is served.
      // The urlPattern is copied into sw.js, so it may use only literals.
      runtimeCaching: [
        {
          urlPattern: ({ request, url }) =>
            request.mode === 'navigate' && (url.pathname === '/admin' || url.pathname.startsWith('/admin/')),
          handler: 'NetworkOnly',
          options: { precacheFallback: { fallbackURL: ADMIN_SHELL_URL } },
        },
      ],
    },
  };
}
