// @ts-check
// `node web/scripts/live-checks.mjs --origin <site address>` (SEC-05, 14 D-23, plan 14-20): the exposure and header checks
// of the owner-started live audit (.github/workflows/live-audit.yml). Three GET requests, nothing else:
//   - /openapi/v1.json and /scalar must answer 404 (the API docs exist in Development only);
//   - / must answer 200 with exactly one X-Frame-Options header whose value is DENY (IIS adds it, plan 14-03) and with a
//     strict Content-Security-Policy (no unsafe-inline, no unsafe-eval, no wildcard or whole-scheme script source,
//     frame-ancestors 'none').
// It exits 1 when any check fails. The address is the site's real one on the live run and the run log is public, so it is
// never printed, and a network error is reported as a fixed sentence without the error text. Node built-ins only.
import path from 'node:path';
import { fileURLToPath } from 'node:url';

/** 14 D-06: the one scanner user agent, so the bot filter keeps these requests out of Visitor Stats. */
export const LIVE_USER_AGENT = 'Mozilla/5.0 (compatible; OWASP-ZAP/2.17.0; CSPS security scan)';

export const BAD_ORIGIN =
  'SITE_ORIGIN must be an https address with no path, query or sign-in details, in lower case, with no :443 and no slash at the end.';

const DOCS_PATHS = Object.freeze(['/openapi/v1.json', '/scalar']);

/** Scheme sources that allow any host, so they are not strict in default-src or script-src. */
const OPEN_SCHEMES = Object.freeze(['http:', 'https:', 'data:', 'blob:']);

/**
 * @typedef {{ readonly name: string, readonly ok: boolean, readonly detail: string }} CheckResult
 * @typedef {{ readonly ok: boolean, readonly results: readonly CheckResult[] }} LiveResult
 * @typedef {{ readonly fetch: (url: string, init?: RequestInit) => Promise<Response> }} FetchDeps
 * @typedef {FetchDeps & { readonly log: (line: string) => void }} CliDeps
 */

/**
 * The site origin when the value is already exactly an https origin (lower case, no default port, no slash, path, query or
 * sign-in details); otherwise null. ZAP and triage use the raw value, so only that one form is accepted.
 * @param {string | undefined} raw
 * @returns {string | null}
 */
export function parseOrigin(raw) {
  const value = raw ?? '';
  let url;
  try {
    url = new URL(value);
  } catch {
    return null;
  }
  return url.protocol === 'https:' && url.origin === value ? url.origin : null;
}

/**
 * The origin named by `--origin <address>` or `--origin=<address>`, or null when it is missing or not a plain https origin.
 * @param {readonly string[]} args
 * @returns {string | null}
 */
export function originFromArgs(args) {
  const index = args.indexOf('--origin');
  const joined = args.find((arg) => arg.startsWith('--origin='));
  const raw = index >= 0 ? args[index + 1] : joined?.slice('--origin='.length);
  return parseOrigin(raw);
}

/**
 * One GET with the scanner agent. Redirects are not followed, so a docs path that redirects is not mistaken for a 404.
 * @param {FetchDeps} deps
 * @param {string} url
 * @returns {Promise<Response | null>} null when the request could not be made.
 */
async function get(deps, url) {
  try {
    return await deps.fetch(url, {
      method: 'GET',
      redirect: 'manual',
      headers: { 'User-Agent': LIVE_USER_AGENT },
    });
  } catch {
    return null;
  }
}

/**
 * Why a Content-Security-Policy value is not the strict one, or null when it is.
 * @param {string} value
 * @returns {string | null}
 */
function cspProblem(value) {
  if (value.includes(',')) {
    return 'it holds more than one policy';
  }
  /** @type {Map<string, string[]>} */
  const directives = new Map();
  for (const part of value.split(';')) {
    const [name, ...sources] = part.trim().split(/\s+/);
    // A browser uses the first copy of a repeated directive and ignores the rest.
    if (name !== undefined && name !== '' && !directives.has(name.toLowerCase())) {
      directives.set(
        name.toLowerCase(),
        sources.map((source) => source.toLowerCase()),
      );
    }
  }
  if (!directives.get('default-src')?.includes("'self'")) {
    return "default-src is not 'self'";
  }
  if (!directives.get('frame-ancestors')?.includes("'none'")) {
    return "frame-ancestors is not 'none'";
  }
  for (const [name, sources] of directives) {
    if (sources.includes("'unsafe-inline'") || sources.includes("'unsafe-eval'")) {
      return `${name} allows unsafe code`;
    }
    if (name === 'default-src' || name === 'script-src') {
      if (sources.includes('*')) {
        return `${name} allows any source`;
      }
      const scheme = sources.find((source) => OPEN_SCHEMES.includes(source));
      if (scheme !== undefined) {
        return `${name} allows any ${scheme} source`;
      }
    }
  }
  return null;
}

/**
 * Runs the checks in order against one origin.
 * @param {string} origin a plain https origin
 * @param {FetchDeps} deps
 * @returns {Promise<LiveResult>}
 */
export async function runLiveChecks(origin, deps) {
  /** @type {CheckResult[]} */
  const results = [];

  for (const docsPath of DOCS_PATHS) {
    const name = `GET ${docsPath} answers 404`;
    const response = await get(deps, `${origin}${docsPath}`);
    if (response === null) {
      results.push({ name, ok: false, detail: 'it could not be reached' });
    } else {
      const ok = response.status === 404;
      results.push({ name, ok, detail: ok ? '' : `it answered ${String(response.status)}` });
    }
  }

  const frameName = 'GET / sends exactly one X-Frame-Options DENY';
  const cspName = 'GET / sends the strict Content-Security-Policy';
  const home = await get(deps, `${origin}/`);
  if (home?.status !== 200) {
    const detail = home === null ? 'it could not be reached' : `the home page answered ${String(home.status)}`;
    results.push({ name: frameName, ok: false, detail }, { name: cspName, ok: false, detail });
  } else {
    // Two X-Frame-Options headers are joined by fetch into "DENY, DENY", so only the exact value passes.
    const frame = home.headers.get('x-frame-options');
    const frameOk = frame === 'DENY';
    results.push({
      name: frameName,
      ok: frameOk,
      detail: frameOk ? '' : frame === null ? 'the header is missing' : 'the header is not a single DENY',
    });

    const csp = home.headers.get('content-security-policy');
    const problem = csp === null ? 'the header is missing' : cspProblem(csp);
    results.push({ name: cspName, ok: problem === null, detail: problem ?? '' });
  }

  return { ok: results.every((result) => result.ok), results };
}

/**
 * The command line: prints one PASS or FAIL line per check and returns the exit code.
 * @param {readonly string[]} args
 * @param {CliDeps} deps
 * @returns {Promise<number>}
 */
export async function runCli(args, deps) {
  const origin = originFromArgs(args);
  if (origin === null) {
    deps.log(BAD_ORIGIN);
    return 1;
  }
  // --check-origin: the address check alone, run by the ZAP step before the scanner starts.
  if (args.includes('--check-origin')) {
    return 0;
  }
  const result = await runLiveChecks(origin, deps);
  for (const check of result.results) {
    deps.log(check.ok ? `PASS ${check.name}` : `FAIL ${check.name}: ${check.detail}`);
  }
  return result.ok ? 0 : 1;
}

const invokedPath = process.argv[1];
if (invokedPath !== undefined && path.resolve(invokedPath) === fileURLToPath(import.meta.url)) {
  process.exitCode = await runCli(process.argv.slice(2), {
    fetch: (url, init) => fetch(url, init),
    log: (line) => {
      process.stdout.write(`${line}\n`);
    },
  });
}
