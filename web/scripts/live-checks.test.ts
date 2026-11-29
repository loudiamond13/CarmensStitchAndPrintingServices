// @vitest-environment node
// Pins the live exposure and header checks (SEC-05, 14 D-23, plan 14-20). Every case drives live-checks.mjs through a fake
// fetch on a fake origin, so no request leaves the machine. The origin is the site's real address on the live run, so it
// must never be printed: the run log is public.
import { describe, expect, it } from 'vitest';
import { LIVE_USER_AGENT, originFromArgs, parseOrigin, runCli, runLiveChecks } from './live-checks.mjs';

const ORIGIN = 'https://example.test';
const STRICT_CSP =
  "default-src 'self'; script-src 'self'; style-src 'self'; frame-ancestors 'none'; base-uri 'self'; object-src 'none'";

interface Scripted {
  readonly status: number;
  readonly headers?: readonly (readonly [string, string])[];
}

/** A fake site: the safe answers by default, with per-path overrides. */
function site(overrides: Record<string, Scripted> = {}) {
  const calls: { url: string; init: RequestInit | undefined }[] = [];
  const defaults: Record<string, Scripted> = {
    '/openapi/v1.json': { status: 404 },
    '/scalar': { status: 404 },
    '/': {
      status: 200,
      headers: [
        ['X-Frame-Options', 'DENY'],
        ['Content-Security-Policy', STRICT_CSP],
      ],
    },
  };
  const fetch = (url: string, init?: RequestInit): Promise<Response> => {
    calls.push({ url, init });
    const path = url.replace(ORIGIN, '');
    const scripted = overrides[path] ?? defaults[path];
    if (scripted === undefined) {
      throw new Error('The test scripted no answer.');
    }
    const headers = new Headers();
    for (const [name, value] of scripted.headers ?? []) {
      headers.append(name, value);
    }
    return Promise.resolve(new Response(null, { status: scripted.status, headers }));
  };
  return { fetch, calls };
}

describe('runLiveChecks (live-checks.mjs)', () => {
  it('passes when the docs are 404 and the home page has one DENY and a strict CSP', async () => {
    const { fetch, calls } = site();

    const result = await runLiveChecks(ORIGIN, { fetch });

    expect(result.ok).toBe(true);
    expect(result.results.map((entry) => entry.name)).toEqual([
      'GET /openapi/v1.json answers 404',
      'GET /scalar answers 404',
      'GET / sends exactly one X-Frame-Options DENY',
      'GET / sends the strict Content-Security-Policy',
    ]);
    expect(result.results.every((entry) => entry.ok)).toBe(true);
    expect(calls.map((call) => call.url)).toEqual([`${ORIGIN}/openapi/v1.json`, `${ORIGIN}/scalar`, `${ORIGIN}/`]);
  });

  it('only ever sends GET with the scanner user agent and never follows a redirect', async () => {
    const { fetch, calls } = site();

    await runLiveChecks(ORIGIN, { fetch });

    for (const call of calls) {
      expect(call.init?.method).toBe('GET');
      expect(call.init?.redirect).toBe('manual');
      expect(call.init?.headers).toEqual({ 'User-Agent': LIVE_USER_AGENT });
    }
    expect(LIVE_USER_AGENT).toBe('Mozilla/5.0 (compatible; OWASP-ZAP/2.17.0; CSPS security scan)');
  });

  it.each(['/openapi/v1.json', '/scalar'])('fails when %s answers 200, naming the check', async (path) => {
    const { fetch } = site({ [path]: { status: 200 } });

    const result = await runLiveChecks(ORIGIN, { fetch });

    expect(result.ok).toBe(false);
    const failed = result.results.filter((entry) => !entry.ok);
    expect(failed.map((entry) => entry.name)).toEqual([`GET ${path} answers 404`]);
    expect(failed[0]?.detail).toBe('it answered 200');
  });

  it('fails when a docs path answers with a redirect, because only 404 is accepted', async () => {
    const { fetch } = site({ '/scalar': { status: 302, headers: [['Location', '/elsewhere']] } });

    const result = await runLiveChecks(ORIGIN, { fetch });

    expect(result.results.filter((entry) => !entry.ok).map((entry) => entry.detail)).toEqual(['it answered 302']);
  });

  it('fails on two X-Frame-Options values', async () => {
    const { fetch } = site({
      '/': {
        status: 200,
        headers: [
          ['X-Frame-Options', 'DENY'],
          ['X-Frame-Options', 'DENY'],
          ['Content-Security-Policy', STRICT_CSP],
        ],
      },
    });

    const result = await runLiveChecks(ORIGIN, { fetch });

    expect(result.ok).toBe(false);
    expect(result.results.filter((entry) => !entry.ok).map((entry) => entry.name)).toEqual([
      'GET / sends exactly one X-Frame-Options DENY',
    ]);
  });

  it.each([
    ['SAMEORIGIN', [['X-Frame-Options', 'SAMEORIGIN']] as const],
    ['no header', [] as const],
  ])('fails when X-Frame-Options is %s', async (_label, frame) => {
    const { fetch } = site({
      '/': { status: 200, headers: [...frame, ['Content-Security-Policy', STRICT_CSP]] },
    });

    const result = await runLiveChecks(ORIGIN, { fetch });

    expect(result.results.filter((entry) => !entry.ok).map((entry) => entry.name)).toEqual([
      'GET / sends exactly one X-Frame-Options DENY',
    ]);
  });

  it('fails on a missing CSP, naming the check', async () => {
    const { fetch } = site({ '/': { status: 200, headers: [['X-Frame-Options', 'DENY']] } });

    const result = await runLiveChecks(ORIGIN, { fetch });

    expect(result.ok).toBe(false);
    const failed = result.results.filter((entry) => !entry.ok);
    expect(failed.map((entry) => entry.name)).toEqual(['GET / sends the strict Content-Security-Policy']);
    expect(failed[0]?.detail).toBe('the header is missing');
  });

  it.each([
    [
      "script-src 'self' 'unsafe-inline'",
      "default-src 'self'; script-src 'self' 'unsafe-inline'; frame-ancestors 'none'",
    ],
    ["script-src 'self' 'unsafe-eval'", "default-src 'self'; script-src 'self' 'unsafe-eval'; frame-ancestors 'none'"],
    ['no default-src', "script-src 'self'; frame-ancestors 'none'"],
    ['no frame-ancestors', "default-src 'self'; script-src 'self'"],
    ['a wildcard script source', "default-src 'self'; script-src *; frame-ancestors 'none'"],
    ['two policies', "default-src 'self'; frame-ancestors 'none', default-src 'self'"],
    ['an https: script source', "default-src 'self'; script-src 'self' https:; frame-ancestors 'none'"],
    ['an http: script source', "default-src 'self'; script-src 'self' HTTP:; frame-ancestors 'none'"],
    ['a data: script source', "default-src 'self'; script-src 'self' data:; frame-ancestors 'none'"],
    ['a blob: default source', "default-src 'self' blob:; frame-ancestors 'none'"],
    ['a repeated directive whose first copy is open', "default-src *; default-src 'self'; frame-ancestors 'none'"],
  ])('fails a CSP with %s', async (_label, csp) => {
    const { fetch } = site({
      '/': {
        status: 200,
        headers: [
          ['X-Frame-Options', 'DENY'],
          ['Content-Security-Policy', csp],
        ],
      },
    });

    const result = await runLiveChecks(ORIGIN, { fetch });

    expect(result.results.filter((entry) => !entry.ok).map((entry) => entry.name)).toEqual([
      'GET / sends the strict Content-Security-Policy',
    ]);
  });

  it('fails the home checks when the home page itself does not answer 200', async () => {
    const { fetch } = site({ '/': { status: 503 } });

    const result = await runLiveChecks(ORIGIN, { fetch });

    expect(result.ok).toBe(false);
    expect(result.results.filter((entry) => !entry.ok).map((entry) => entry.detail)).toEqual([
      'the home page answered 503',
      'the home page answered 503',
    ]);
  });

  it('reports a network error as a failed check without the error text', async () => {
    const fetch = (): Promise<Response> => Promise.reject(new Error('connect ECONNREFUSED example.test:443'));

    const result = await runLiveChecks(ORIGIN, { fetch });

    expect(result.ok).toBe(false);
    expect(result.results.every((entry) => !entry.ok)).toBe(true);
    expect(JSON.stringify(result)).not.toContain('ECONNREFUSED');
    expect(JSON.stringify(result)).not.toContain('example.test');
  });
});

describe('parseOrigin and originFromArgs (live-checks.mjs)', () => {
  it('accepts a plain https origin written exactly as its own origin', () => {
    expect(parseOrigin('https://example.test')).toBe(ORIGIN);
    expect(parseOrigin('https://example.test:8443')).toBe('https://example.test:8443');
  });

  // ZAP and triage get the raw value, so any form that is not already the origin is refused (WR-01).
  it.each([
    undefined,
    '',
    'example.test',
    'http://example.test',
    'https://example.test/path',
    'https://example.test/?q=1',
    'https://user:pass@example.test',
    'ftp://example.test',
    'https://example.test/',
    ' https://example.test',
    'https://EXAMPLE.test',
    'https://example.test:443',
    'https:example.test',
  ])('refuses %s', (raw) => {
    expect(parseOrigin(raw)).toBeNull();
  });

  it('reads --origin from the arguments', () => {
    expect(originFromArgs(['--origin', ORIGIN])).toBe(ORIGIN);
    expect(originFromArgs([`--origin=${ORIGIN}`])).toBe(ORIGIN);
    expect(originFromArgs([])).toBeNull();
    expect(originFromArgs(['--origin'])).toBeNull();
    expect(originFromArgs(['--origin', 'http://example.test'])).toBeNull();
  });
});

describe('runCli (live-checks.mjs)', () => {
  it('exits 0 and prints one PASS line per check, never the origin', async () => {
    const { fetch } = site();
    const lines: string[] = [];

    const code = await runCli(['--origin', ORIGIN], { fetch, log: (line: string) => lines.push(line) });

    expect(code).toBe(0);
    expect(lines.filter((line) => line.startsWith('PASS '))).toHaveLength(4);
    expect(lines.join('\n')).not.toContain('example.test');
  });

  it('exits 1 on any failed check and prints FAIL with the reason', async () => {
    const { fetch } = site({ '/scalar': { status: 200 } });
    const lines: string[] = [];

    const code = await runCli(['--origin', ORIGIN], { fetch, log: (line: string) => lines.push(line) });

    expect(code).toBe(1);
    expect(lines).toContain('FAIL GET /scalar answers 404: it answered 200');
  });

  it('exits 1 with a plain sentence and no request when the origin is missing or not https', async () => {
    const { fetch, calls } = site();
    const lines: string[] = [];

    const code = await runCli(['--origin', 'http://example.test'], { fetch, log: (line: string) => lines.push(line) });

    expect(code).toBe(1);
    expect(calls).toHaveLength(0);
    expect(lines.join('\n')).toContain('SITE_ORIGIN must be an https address with no path');
    expect(lines.join('\n')).not.toContain('example.test');
  });

  it('with --check-origin only checks the address and sends no request', async () => {
    const { fetch, calls } = site();
    const lines: string[] = [];
    const log = (line: string) => lines.push(line);

    expect(await runCli(['--check-origin', '--origin', ORIGIN], { fetch, log })).toBe(0);
    expect(await runCli(['--check-origin', '--origin', `${ORIGIN}/`], { fetch, log })).toBe(1);

    expect(calls).toHaveLength(0);
    expect(lines).toHaveLength(1);
    expect(lines[0]).toContain('SITE_ORIGIN must be an https address with no path');
  });
});
