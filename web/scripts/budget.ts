// PERF-01 bundle budgets (research Pattern 12). Pure evaluation over a chunk graph; vite-budget-plugin.ts builds the
// graph from the real Rolldown bundle and fails the build through this.error when the report is not ok.
//
// - Sizes are gzip level 9 bytes, and 1 KB = 1000 B. A value exactly at its limit passes (<=).
// - Initial JS of a route = closure(entry chunk imports) ∪ closure(route chunk imports): the index.html entry chunk,
//   every route module chunk that route renders, and every chunk they import statically, each counted once. Dynamic
//   imports are not followed; they load later.
// - Module ids and facade ids are paths relative to the web root, with forward slashes (`src/core/routes/...`, `index.html`).

export interface BudgetChunk {
  readonly fileName: string;
  readonly gzipSize: number;
  readonly isEntry: boolean;
  readonly isDynamicEntry: boolean;
  readonly facadeModuleId: string | null;
  /** File names of the chunks this chunk imports statically. */
  readonly imports: readonly string[];
  /** File names of the chunks this chunk loads on demand. Only the showcase rule follows them (D-117). */
  readonly dynamicImports?: readonly string[] | undefined;
  readonly moduleIds: readonly string[];
}

export interface BudgetAsset {
  readonly fileName: string;
  readonly gzipSize: number;
}

export interface BudgetGraph {
  readonly chunks: readonly BudgetChunk[];
  /** Every emitted file that is not a chunk (CSS, fonts, images, HTML). */
  readonly assets: readonly BudgetAsset[];
}

/**
 * What one build is, decided by its Vite mode and never by an environment flag (D-20, TOOL-CR-01):
 * - `production`: the build that ships. index.html is its only entry and no dev-only module may ship code.
 * - `dev-routes`: the e2e and budget builds. The admin routes are in, and index.html is still the only entry, so the
 *   budgets measure the shipped topology with the admin routes added.
 * - `parity`: the test-only build of `npm run parity`. It also has the parity page (parity.html) as a second entry, and
 *   its public JS size is shown but not checked (14 D-104).
 */
export type BudgetBuild = 'production' | 'dev-routes' | 'parity';

export interface BudgetOptions {
  readonly build: BudgetBuild;
}

/** The HTML entry of the parity page; only the parity build may have it (WEB-02, D-33). */
export const PARITY_ENTRY = 'parity.html';

export type BudgetName = 'publicJs' | 'adminJs' | 'css' | 'quoteFormJs';

export interface BudgetMeasurement {
  readonly name: BudgetName;
  readonly label: string;
  /** The public page this measures, for the public JS rows. */
  readonly route?: PublicRouteName;
  /** Null when the value could not be measured (a missing route module); the report then has an error. */
  readonly bytes: number | null;
  readonly limit: number;
  readonly files: readonly string[];
}

export interface BudgetReport {
  readonly ok: boolean;
  readonly build: BudgetBuild;
  readonly devRoutes: boolean;
  /** The largest of the public pages' figures; null when any page could not be measured. */
  readonly publicJs: number | null;
  /** The initial JS of each public page with the layout, in gzip bytes; null when that page could not be measured. */
  readonly publicRoutes: Readonly<Record<PublicRouteName, number | null>>;
  readonly adminJs: number | null;
  readonly css: number | null;
  readonly measurements: readonly BudgetMeasurement[];
  readonly errors: readonly string[];
  readonly notes: readonly string[];
  readonly table: string;
}

/** The PERF-01 limits in gzip bytes (1 KB = 1000 B). Never raise one to make a build pass (docs/web/budgets.md). */
export const BUDGETS = Object.freeze({ publicJs: 150_000, adminJs: 250_000, css: 35_000, quoteFormJs: 45_000 });

/** The module whose own lazy chunk is the quote form piece (D-35). */
export const QUOTE_FORM_CHUNK = 'src/modules/public/components/QuoteForm.tsx';

/**
 * Public initial JS in the admin-included topology (the dev-route builds) above this adds a note, not an error: the
 * Phase 4 trigger for splitting the component barrels (research Flag 4).
 */
export const BARREL_SPLIT_TRIGGER = 135_000;

/** The HTML entry whose chunk every route loads first. */
export const MAIN_ENTRY = 'index.html';

/** The public layout every public page renders inside. */
export const PUBLIC_LAYOUT = 'src/layouts/PublicLayout.tsx';

/** The lazy layout that holds the one NuqsAdapter (WEB-10); only the Gallery route loads it. */
export const URL_STATE_LAYOUT = 'src/lib/url-state/UrlStateLayout.tsx';

/** The public pages, in the order the report lists them. */
export const PUBLIC_ROUTE_NAMES = [
  'home',
  'products',
  'gallery',
  'contact',
  'privacy',
  'terms',
  'accessibility',
  'notFound',
] as const;

export type PublicRouteName = (typeof PUBLIC_ROUTE_NAMES)[number];

const HOME_PAGE = 'src/modules/public/pages/HomePage.tsx';

/** The chunk the legal routes fetch before their page (router.tsx `legalPage`), so it is part of their first view. Counted since plan 12-32 (D-42). */
export const LEGAL_LOADERS = 'src/modules/public/legalLoaders.ts';

/**
 * The route modules each public page loads first (PUB-01, RESEARCH P-7): the layout plus the page, measured as one route
 * each, so a page that grows is named and the others are not blamed. The Gallery route also loads the URL-state layout,
 * and the three legal routes also load their loader chunk.
 */
export const PUBLIC_ROUTES: Readonly<Record<PublicRouteName, readonly string[]>> = Object.freeze({
  home: Object.freeze([PUBLIC_LAYOUT, HOME_PAGE]),
  products: Object.freeze([PUBLIC_LAYOUT, 'src/modules/public/pages/ProductsPage.tsx']),
  gallery: Object.freeze([PUBLIC_LAYOUT, URL_STATE_LAYOUT, 'src/modules/public/pages/GalleryPage.tsx']),
  contact: Object.freeze([PUBLIC_LAYOUT, 'src/modules/public/pages/ContactPage.tsx']),
  privacy: Object.freeze([PUBLIC_LAYOUT, LEGAL_LOADERS, 'src/modules/public/pages/PrivacyPolicyPage.tsx']),
  terms: Object.freeze([PUBLIC_LAYOUT, LEGAL_LOADERS, 'src/modules/public/pages/TermsPage.tsx']),
  accessibility: Object.freeze([PUBLIC_LAYOUT, LEGAL_LOADERS, 'src/modules/public/pages/AccessibilityPage.tsx']),
  notFound: Object.freeze([PUBLIC_LAYOUT, 'src/modules/public/pages/NotFoundPage.tsx']),
});

/**
 * The route modules the production build preloads (PERF-02): the layout and the Home page, which is where a visitor
 * lands. Preloading every page would make a phone fetch pages it may never open.
 */
export const PUBLIC_PRELOAD_ROUTE: readonly string[] = Object.freeze([PUBLIC_LAYOUT, HOME_PAGE]);

/** Module prefixes the Gallery route alone may load: nuqs and the URL-state modules (WEB-10). */
export const GALLERY_ONLY_MODULE_PREFIXES: readonly string[] = Object.freeze([
  'node_modules/nuqs/',
  'src/lib/url-state/',
]);

/**
 * The shipped modules a signed-in `/admin` visit loads first: the query client route, the admin route table (the first
 * chunk any /admin visit loads, D-42), the guard, the admin layout, the URL-state layout and the devices page.
 */
export const ADMIN_ROUTE: readonly string[] = Object.freeze([
  'src/core/routes/QueryRoot.tsx',
  'src/modules/admin/routes.tsx',
  'src/layouts/AdminLayout.tsx',
  'src/lib/url-state/UrlStateLayout.tsx',
  'src/modules/admin/pages/SessionsPage.tsx',
  'src/modules/admin/guard.ts',
]);

/** The shipped modules a signed-out visit to `/admin` loads first: the query client route, the admin route table (D-42), the guard, the auth layout and the sign-in page. */
export const ADMIN_SIGN_IN_ROUTE: readonly string[] = Object.freeze([
  'src/core/routes/QueryRoot.tsx',
  'src/modules/admin/routes.tsx',
  'src/layouts/AuthLayout.tsx',
  'src/modules/admin/pages/SignInPage.tsx',
  'src/modules/admin/guard.ts',
]);

/**
 * Module path prefixes that must never reach a production build (D-20, CWE-489). Since Phase 4 the guarded admin app
 * ships; since plan 05-35 so does the component showcase (D-33), with the modules it renders. What stays out is the
 * look-equality parity entry, the visual parity code, the dev-only preview page with its copy, and the dev-only public
 * layout check page.
 */
export const DEV_ONLY_MODULE_PREFIXES: readonly string[] = Object.freeze([
  'src/modules/admin/pages/AdminPreviewPage',
  'src/modules/admin/previewCopy',
  'src/modules/public/pages/PublicLayoutCheckPage',
  'src/dev/parity-main',
  'visual/',
]);

/**
 * Module path prefixes that may reach a production build only inside the showcase's lazy chunks (D-33, D-41 Q3): the
 * showcase page and its parts, and `src/dev/` (the scenario demo data, the kit and the previews it renders). A chunk
 * that holds one must not be loaded by the public or admin initial JS, and only the showcase page's own chunk may
 * load it.
 */
export const SHOWCASE_ONLY_MODULE_PREFIXES: readonly string[] = Object.freeze([
  'src/dev/',
  'src/modules/admin/components/showcase/',
  'src/modules/admin/pages/ComponentShowcasePage',
]);

/** The route module of the component showcase; its chunk is the one entry point of the showcase-only modules. */
export const SHOWCASE_PAGE = 'src/modules/admin/pages/ComponentShowcasePage.tsx';

const isDevOnly = (moduleId: string): boolean => DEV_ONLY_MODULE_PREFIXES.some((prefix) => moduleId.startsWith(prefix));
const isShowcaseOnly = (moduleId: string): boolean =>
  SHOWCASE_ONLY_MODULE_PREFIXES.some((prefix) => moduleId.startsWith(prefix));
/** A showcase-only module the dev-only rule does not already name (`src/dev/parity-main` sits under `src/dev/`). */
const isShowcaseHeld = (moduleId: string): boolean => isShowcaseOnly(moduleId) && !isDevOnly(moduleId);

/**
 * 14 D-12: the worker's page-side code is for the staff portal only. vite-plugin-pwa resolves its virtual register module
 * under /@vite-plugin-pwa/, and that module imports workbox-window; neither may reach a public page.
 */
const WORKER_PAGE_MODULE_PREFIXES: readonly string[] = Object.freeze([
  'node_modules/workbox-window/',
  '/@vite-plugin-pwa/virtual:pwa-register',
  'virtual:pwa-register',
]);

/**
 * Module ids the public initial JS must never contain (PERF-02): TanStack Query and the admin app load with the admin
 * chunks, so a public page ships only what it needs. No admin module is allowed, the route table included: the router
 * loads it lazily on the first navigation under /admin (D-42). The Gallery route alone may load nuqs and the
 * URL-state modules (GALLERY_ONLY_MODULE_PREFIXES, WEB-10).
 */
export const PUBLIC_FORBIDDEN_MODULE_PREFIXES: readonly string[] = Object.freeze([
  'node_modules/@tanstack/',
  'node_modules/nuqs/',
  'node_modules/react-hook-form/',
  'node_modules/@hookform/',
  'node_modules/zod/',
  'src/lib/query/',
  'src/lib/url-state/',
  'src/lib/forms/',
  'src/core/routes/QueryRoot',
  'src/layouts/AdminLayout',
  'src/layouts/AuthLayout',
  'src/modules/admin/',
  ...WORKER_PAGE_MODULE_PREFIXES,
]);

/** Output folders of the parity reference (web/.reference-dist, web/visual/.reference-src); never inside a build (02-13). */
export const REFERENCE_FOLDERS: readonly string[] = Object.freeze(['.reference-dist', '.reference-src']);

const LABELS: Readonly<Record<BudgetName, string>> = {
  publicJs: 'public JS',
  adminJs: 'admin JS',
  css: 'CSS',
  quoteFormJs: 'Quote form',
};

/** Bytes as kilobytes with 1 KB = 1000 B, two decimals. */
export function formatKb(bytes: number): string {
  return `${(bytes / 1000).toFixed(2)} KB`;
}

/**
 * The gzip size of the given chunks plus every chunk they import statically, each counted once.
 * Throws when an import names a chunk the graph does not hold (fail closed).
 */
export function routeInitialSize(
  chunks: readonly BudgetChunk[],
  roots: readonly string[],
): { bytes: number; files: string[] } {
  const byName = new Map(chunks.map((c) => [c.fileName, c]));
  const seen = new Set<string>();
  const pending = [...roots];
  let bytes = 0;
  for (let next = pending.shift(); next !== undefined; next = pending.shift()) {
    if (seen.has(next)) {
      continue;
    }
    const current = byName.get(next);
    if (current === undefined) {
      throw new Error(`budget: the chunk graph has no chunk named ${next}.`);
    }
    seen.add(next);
    bytes += current.gzipSize;
    pending.push(...current.imports);
  }
  return { bytes, files: [...seen] };
}

function measureRoute(
  graph: BudgetGraph,
  entry: BudgetChunk | undefined,
  name: 'publicJs' | 'adminJs',
  modules: readonly string[],
  errors: string[],
  label: string = LABELS[name],
): BudgetMeasurement {
  const roots: string[] = [];
  let complete = entry !== undefined;
  if (entry !== undefined) {
    roots.push(entry.fileName);
  }
  for (const module of modules) {
    // Usually the route module is the facade of its own lazy chunk. In the dev-route builds the parity entry imports
    // some route modules statically, so they sit inside a shared chunk; the router's dynamic import then loads that
    // chunk, so it is the route chunk.
    const routeChunk =
      graph.chunks.find((c) => c.facadeModuleId === module) ?? graph.chunks.find((c) => c.moduleIds.includes(module));
    if (routeChunk === undefined) {
      errors.push(`${LABELS[name]}: the route module ${module} has no chunk, so the route cannot be measured.`);
      complete = false;
    } else {
      roots.push(routeChunk.fileName);
    }
  }
  if (!complete) {
    return { name, label, bytes: null, limit: BUDGETS[name], files: [] };
  }
  try {
    const { bytes, files } = routeInitialSize(graph.chunks, roots);
    return { name, label, bytes, limit: BUDGETS[name], files };
  } catch (error: unknown) {
    errors.push(`${LABELS[name]}: ${error instanceof Error ? error.message : String(error)}`);
    return { name, label, bytes: null, limit: BUDGETS[name], files: [] };
  }
}

/**
 * The quote form piece (D-35): the chunk that holds QUOTE_FORM_CHUNK with every chunk it imports statically, each counted once,
 * minus the chunks the Contact route already loads (the form is loaded after the page, so only what it adds counts here).
 * Fails closed when no chunk holds the form.
 */
function measureQuoteForm(graph: BudgetGraph, contactFiles: readonly string[], errors: string[]): BudgetMeasurement {
  const name = 'quoteFormJs';
  const label = LABELS[name];
  const limit = BUDGETS[name];
  const formChunk =
    graph.chunks.find((c) => c.facadeModuleId === QUOTE_FORM_CHUNK) ??
    graph.chunks.find((c) => c.moduleIds.includes(QUOTE_FORM_CHUNK));
  if (formChunk === undefined) {
    errors.push(`${label}: the route module ${QUOTE_FORM_CHUNK} has no chunk, so the quote form cannot be measured.`);
    return { name, label, bytes: null, limit, files: [] };
  }
  try {
    const { files } = routeInitialSize(graph.chunks, [formChunk.fileName]);
    const already = new Set(contactFiles);
    const own = files.filter((file) => !already.has(file));
    const byName = new Map(graph.chunks.map((c) => [c.fileName, c]));
    const bytes = own.reduce((sum, file) => sum + (byName.get(file)?.gzipSize ?? 0), 0);
    return { name, label, bytes, limit, files: own };
  } catch (error: unknown) {
    errors.push(`${label}: ${error instanceof Error ? error.message : String(error)}`);
    return { name, label, bytes: null, limit, files: [] };
  }
}

function renderTable(
  measurements: readonly BudgetMeasurement[],
  sizeChecked: (m: BudgetMeasurement) => boolean,
): string {
  const rows = measurements.map((m) => {
    let result = 'ok';
    if (m.bytes === null) {
      result = 'NOT MEASURED';
    } else if (!sizeChecked(m)) {
      result = 'not checked (D-104)';
    } else if (m.bytes > m.limit) {
      result = 'OVER';
    }
    return [m.label, m.bytes === null ? '—' : formatKb(m.bytes), formatKb(m.limit), result];
  });
  const header = ['Measure', 'Size (gzip -9)', 'Limit', 'Result'];
  const widths = header.map((h, column) => Math.max(h.length, ...rows.map((row) => (row[column] ?? '').length)));
  const line = (cells: readonly string[]): string =>
    `| ${cells.map((cell, column) => cell.padEnd(widths[column] ?? 0)).join(' | ')} |`;
  return [
    'Bundle budgets (PERF-01; 1 KB = 1000 B)',
    line(header),
    line(widths.map((w) => '-'.repeat(w))),
    ...rows.map(line),
  ].join('\n');
}

/**
 * The chunks the showcase page loads: its static closure, plus what a chunk holding showcase modules loads on demand
 * (D-117). On-demand loads from other chunks, such as the router's lazy pages, are not followed.
 */
function showcaseReach(chunks: readonly BudgetChunk[], page: string): ReadonlySet<string> {
  const byName = new Map(chunks.map((c) => [c.fileName, c]));
  const seen = new Set<string>();
  const pending = [page];
  for (let next = pending.shift(); next !== undefined; next = pending.shift()) {
    if (seen.has(next)) {
      continue;
    }
    const current = byName.get(next);
    if (current === undefined) {
      throw new Error(`budget: the chunk graph has no chunk named ${next}.`);
    }
    seen.add(next);
    pending.push(...current.imports);
    if (current.moduleIds.some(isShowcaseHeld)) {
      pending.push(...(current.dynamicImports ?? []));
    }
  }
  return seen;
}

/**
 * The showcase rule of the production build (D-33, D-41 Q3): every chunk that holds a showcase-only module is outside the
 * public and admin initial JS, is loaded by the showcase page's chunks, and is imported by no chunk outside the showcase.
 */
function showcaseErrors(graph: BudgetGraph, initialFiles: ReadonlySet<string>): string[] {
  const holders = graph.chunks.filter((c) => c.moduleIds.some(isShowcaseHeld));
  if (holders.length === 0) {
    return [];
  }
  const errors: string[] = [];
  const page =
    graph.chunks.find((c) => c.facadeModuleId === SHOWCASE_PAGE) ??
    graph.chunks.find((c) => c.moduleIds.includes(SHOWCASE_PAGE));
  let reach: ReadonlySet<string> | null = null;
  if (page === undefined) {
    errors.push(
      `The production build holds showcase-only modules, but no chunk holds ${SHOWCASE_PAGE}, so they cannot be shown to load lazily (D-33).`,
    );
  } else {
    try {
      reach = showcaseReach(graph.chunks, page.fileName);
    } catch (error: unknown) {
      errors.push(`showcase: ${error instanceof Error ? error.message : String(error)}`);
    }
  }
  const flagged = new Set<string>();
  for (const c of holders) {
    const id = c.moduleIds.find(isShowcaseHeld) ?? '';
    if (initialFiles.has(c.fileName)) {
      errors.push(
        `The production chunk ${c.fileName} contains the showcase-only module ${id}, and the public or admin initial JS loads that chunk (D-33).`,
      );
      flagged.add(c.fileName);
    } else if (reach !== null && !reach.has(c.fileName)) {
      errors.push(
        `The production chunk ${c.fileName} contains the showcase-only module ${id}, but the showcase page does not load it (D-33).`,
      );
      flagged.add(c.fileName);
    }
  }
  if (reach !== null) {
    const reached = reach;
    for (const c of graph.chunks.filter((candidate) => !reached.has(candidate.fileName))) {
      for (const imported of c.imports) {
        if (holders.some((h) => h.fileName === imported) && !flagged.has(imported)) {
          errors.push(
            `The production chunk ${c.fileName} imports ${imported}, which holds showcase-only modules that only the showcase page may load (D-33).`,
          );
        }
      }
    }
  }
  return errors;
}

/** Evaluates the PERF-01 budgets and the build-shape rules over one build's chunk graph. */
export function evaluateBudgets(graph: BudgetGraph, options: BudgetOptions): BudgetReport {
  const errors: string[] = [];
  const notes: string[] = [];

  const entries = graph.chunks.filter((c) => c.isEntry);
  const mainEntries = entries.filter((c) => c.facadeModuleId === MAIN_ENTRY);
  if (mainEntries.length !== 1) {
    errors.push(`The build must have exactly one ${MAIN_ENTRY} entry chunk; found ${String(mainEntries.length)}.`);
  }
  const entry = mainEntries.length === 1 ? mainEntries[0] : undefined;
  const devRoutes = options.build !== 'production';

  // index.html is the only entry of the production, e2e and budget builds; only the parity build adds parity.html.
  const allowedEntries = options.build === 'parity' ? [MAIN_ENTRY, PARITY_ENTRY] : [MAIN_ENTRY];
  for (const extra of entries.filter((c) => c.facadeModuleId === null || !allowedEntries.includes(c.facadeModuleId))) {
    errors.push(
      options.build === 'production'
        ? `The production build has an unexpected entry ${extra.facadeModuleId ?? extra.fileName}.`
        : `The ${options.build} build has an unexpected entry ${extra.facadeModuleId ?? extra.fileName}; only the parity build may add ${PARITY_ENTRY}.`,
    );
  }

  if (options.build === 'production') {
    for (const c of graph.chunks) {
      for (const id of c.moduleIds.filter(isDevOnly)) {
        errors.push(`The production chunk ${c.fileName} contains the dev-only module ${id} (D-20).`);
      }
    }
  }

  // 02-13: the parity reference output never sits inside a build output folder (wwwroot above all).
  for (const fileName of [...graph.chunks, ...graph.assets].map((output) => output.fileName)) {
    if (fileName.split('/').some((segment) => REFERENCE_FOLDERS.includes(segment))) {
      errors.push(`The build emits ${fileName} from a parity reference folder.`);
    }
  }

  // The guarded admin app ships in every build, so admin JS is measured in every build: the larger of the two entries.
  const adminErrors: string[] = [];
  const signedIn = measureRoute(graph, entry, 'adminJs', ADMIN_ROUTE, adminErrors);
  const signedOut = measureRoute(graph, entry, 'adminJs', ADMIN_SIGN_IN_ROUTE, adminErrors);
  errors.push(...new Set(adminErrors));
  const admin =
    signedIn.bytes === null || signedOut.bytes === null
      ? { ...signedIn, bytes: null, files: [] }
      : signedOut.bytes > signedIn.bytes
        ? signedOut
        : signedIn;
  // Each public page is measured with the layout. A module every page needs (the layout) that has no chunk is reported once.
  const publicErrors: string[] = [];
  const publicMeasurements: BudgetMeasurement[] = PUBLIC_ROUTE_NAMES.map((route) => ({
    ...measureRoute(graph, entry, 'publicJs', PUBLIC_ROUTES[route], publicErrors, `${LABELS.publicJs} (${route})`),
    route,
  }));
  errors.push(...new Set(publicErrors));
  const contactFiles = publicMeasurements.find((m) => m.route === 'contact')?.files ?? [];
  const quoteErrors: string[] = [];
  const quoteForm = measureQuoteForm(graph, contactFiles, quoteErrors);
  errors.push(...quoteErrors);
  const measurements: BudgetMeasurement[] = [...publicMeasurements, admin, quoteForm];

  const cssAssets = graph.assets.filter((a) => a.fileName.endsWith('.css'));
  if (cssAssets.length !== 1) {
    errors.push(
      `The build must emit exactly one CSS asset (D-33: a second one means a stray stylesheet import); found ${String(cssAssets.length)}: ${cssAssets.map((a) => a.fileName).join(', ') || 'none'}.`,
    );
  }
  measurements.push({
    name: 'css',
    label: LABELS.css,
    bytes: cssAssets.reduce((sum, a) => sum + a.gzipSize, 0),
    limit: BUDGETS.css,
    files: cssAssets.map((a) => a.fileName),
  });

  if (options.build === 'production') {
    const initialFiles = new Set([
      ...publicMeasurements.flatMap((m) => m.files),
      ...signedIn.files,
      ...signedOut.files,
    ]);
    errors.push(...showcaseErrors(graph, initialFiles));
  }

  // 14 D-104: the look-only parity build never ships, so its public JS size is shown but not checked.
  const sizeChecked = (m: BudgetMeasurement): boolean => !(options.build === 'parity' && m.name === 'publicJs');
  for (const m of measurements) {
    if (sizeChecked(m) && m.bytes !== null && m.bytes > m.limit) {
      errors.push(`${m.label} is ${formatKb(m.bytes)}, over its ${formatKb(m.limit)} limit.`);
    }
  }
  if (options.build === 'parity') {
    notes.push(
      'Note: the parity build does not check the public JS limit (14 D-104). The budget and production builds do.',
    );
  }

  // PERF-02: every chunk of every public page's initial JS is free of TanStack Query and admin code; nuqs and the
  // URL-state modules are allowed only in the Gallery route's chunks (WEB-10). A chunk several pages share is named once.
  // The dev-only ids are reported by the production rule above, so they are not named twice.
  const publicProblems = new Set<string>();
  for (const m of publicMeasurements) {
    const files = new Set(m.files);
    for (const c of graph.chunks.filter((candidate) => files.has(candidate.fileName))) {
      for (const id of c.moduleIds) {
        const devOnly = options.build === 'production' && (isDevOnly(id) || isShowcaseOnly(id));
        const galleryOnly =
          m.route === 'gallery' && GALLERY_ONLY_MODULE_PREFIXES.some((prefix) => id.startsWith(prefix));
        // A virtual module id may carry a leading NUL character; match without it.
        const bareId = id.replace(/^\0/, '');
        if (!devOnly && !galleryOnly && PUBLIC_FORBIDDEN_MODULE_PREFIXES.some((prefix) => bareId.startsWith(prefix))) {
          publicProblems.add(
            WORKER_PAGE_MODULE_PREFIXES.some((prefix) => bareId.startsWith(prefix))
              ? `The public initial JS of the ${m.route ?? 'public'} page (${c.fileName}) contains ${id}: the service worker's page code loads with the admin chunks only (14 D-12).`
              : `The public initial JS (${c.fileName}) contains ${id}: TanStack Query and admin code must load with the admin chunks, and nuqs only with the Gallery route (PERF-02, WEB-10).`,
          );
        }
      }
    }
  }
  errors.push(...publicProblems);

  const publicRoutes = Object.fromEntries(publicMeasurements.map((m) => [m.route, m.bytes])) as Record<
    PublicRouteName,
    number | null
  >;
  const publicSizes = publicMeasurements.map((m) => m.bytes);
  const publicJs = publicSizes.some((bytes) => bytes === null)
    ? null
    : Math.max(...publicSizes.map((bytes) => bytes ?? 0));
  if (devRoutes && publicJs !== null && publicJs > BARREL_SPLIT_TRIGGER) {
    notes.push(
      `Note: public JS in the admin-included topology is ${formatKb(publicJs)}, past the ${formatKb(BARREL_SPLIT_TRIGGER)} trigger for the Phase 4 barrel split (research Flag 4).`,
    );
  }

  const value = (name: BudgetName): number | null => measurements.find((m) => m.name === name)?.bytes ?? null;
  return {
    ok: errors.length === 0,
    build: options.build,
    devRoutes,
    publicJs,
    publicRoutes,
    adminJs: value('adminJs'),
    css: value('css'),
    measurements,
    errors,
    notes,
    table: renderTable(measurements, sizeChecked),
  };
}
