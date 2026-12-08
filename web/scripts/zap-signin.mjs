// @ts-check
// `ZAP_MANAGER_PASSWORD=... node web/scripts/zap-signin.mjs --origin https://localhost:7028 --email <address>` (SEC-05, 14 D-04,
// D-36): the sign-in of the signed-in CI ZAP scan (.github/workflows/zap.yml). It walks the same flow a person walks, with no token
// minted and no change to the app: the invite token from the CI mailbox tool (tools/Csps.CiMailbox), set the password, sign in,
// the emailed code from the tool, verify the code. It prints only the access token on stdout. The password comes from the
// environment, never an argument. Nothing but the access token is ever printed: the invite token, the code, the pending-login
// cookie and the password live inside this process, and every error names a step and a status only. The requests go to
// https://localhost:<port> only, over TLS that is checked against the job's own throwaway certificate (ZAP_CI_KESTREL_CERT).
// Before printing, it opens /api/v1/profile with the new token, so a refused token fails here with the status (14 D-161).
// Node built-ins only.
import { execFileSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { readFileSync } from 'node:fs';
import https from 'node:https';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { AUTH_CHECK_PATH, SCANNER_USER_AGENT } from './zap-requests.mjs';

/**
 * @typedef {{ readonly status: number, readonly json: unknown, readonly setCookies: readonly string[] }} Answer
 * @typedef {{ readonly post: (url: string, body: unknown, headers: Record<string, string>) => Promise<Answer>,
 *   readonly get: (url: string, headers: Record<string, string>) => Promise<Answer>,
 *   readonly mailbox: (kind: 'invite' | 'code') => Promise<string> }} Deps
 * @typedef {{ readonly status: number, readonly stdout: string }} RunResult
 */

const ORIGIN_PATTERN = /^https:\/\/localhost:\d{1,5}$/;
const TICKET_COOKIE = '__Secure-csps_2fa';
const CSRF_HEADER = 'X-CSPS-CSRF';
const INVITE_TOKEN_PATTERN = /^[A-Za-z0-9._~-]{20,128}$/;
const CODE_PATTERN = /^\d{6}$/;
const MACHINE_CODE_PATTERN = /^[a-z0-9][a-z0-9.-]{0,59}$/;
const REQUEST_TIMEOUT_MS = 30_000;
const USAGE =
  'Usage: ZAP_MANAGER_PASSWORD=<password> node web/scripts/zap-signin.mjs --origin https://localhost:<port> --email <address>';

/**
 * Refuses any origin that is not https://localhost:<port>, so the scan can never sign in to another site.
 * @param {string} origin
 */
export function assertLocalOrigin(origin) {
  if (!ORIGIN_PATTERN.test(origin)) {
    throw new Error('The scan origin must be https://localhost:<port>.');
  }
}

/**
 * A mailbox reader for the CI mailbox tool: runs it without a shell, tries again while it has nothing yet (the sign-in code is
 * queued a moment after the answer), and returns the last line it printed. Failures name the exit status and never the output.
 * @param {{ readonly email: string, readonly run: (command: string, args: readonly string[]) => RunResult,
 *   readonly sleep: (ms: number) => Promise<void>, readonly attempts: number, readonly delayMs: number }} options
 * @returns {(kind: 'invite' | 'code') => Promise<string>}
 */
export function createMailbox({ email, run, sleep, attempts, delayMs }) {
  return async (kind) => {
    let status = 1;
    for (let attempt = 1; attempt <= attempts; attempt += 1) {
      const result = run('dotnet', [
        'run',
        '--project',
        'tools/Csps.CiMailbox',
        '--configuration',
        'Release',
        '--no-build',
        '--',
        '--to',
        email,
        '--kind',
        kind,
      ]);
      status = result.status;
      const value = result.stdout
        .split('\n')
        .map((line) => line.trim())
        .filter((line) => line.length > 0)
        .at(-1);
      if (result.status === 0 && value !== undefined) {
        return value;
      }
      if (attempt < attempts) {
        await sleep(delayMs);
      }
    }
    throw new Error(`The mailbox tool gave no ${kind} value (exit status ${String(status)}).`);
  };
}

/**
 * @param {unknown} json
 * @returns {string}
 */
function problemCode(json) {
  const code = typeof json === 'object' && json !== null && 'code' in json ? json.code : undefined;
  return typeof code === 'string' && MACHINE_CODE_PATTERN.test(code) ? ` (${code})` : '';
}

/**
 * @param {string} step what the step does, in plain words
 * @param {Answer} answer
 */
function expectSuccess(step, answer) {
  if (answer.status < 200 || answer.status > 299) {
    throw new Error(`Could not ${step}: the site answered ${String(answer.status)}${problemCode(answer.json)}.`);
  }
}

/**
 * @param {Deps} deps
 * @param {'invite' | 'code'} kind
 * @param {RegExp} shape
 * @returns {Promise<string>}
 */
async function readMailbox(deps, kind, shape) {
  const value = (await deps.mailbox(kind)).trim();
  if (!shape.test(value)) {
    throw new Error(`The mailbox gave an unusable ${kind} value.`);
  }
  return value;
}

/**
 * The pending-login cookie from a sign-in answer, as a Cookie header value.
 * @param {readonly string[]} setCookies
 * @returns {string | null}
 */
function ticketCookie(setCookies) {
  for (const line of setCookies) {
    const pair = line.split(';')[0]?.trim() ?? '';
    if (pair.startsWith(`${TICKET_COOKIE}=`) && pair.length > TICKET_COOKIE.length + 1) {
      return pair;
    }
  }
  return null;
}

/**
 * Walks invite, set password, sign in and code, and returns the access token.
 * @param {{ readonly origin: string, readonly email: string, readonly password: string, readonly deps: Deps }} options
 * @returns {Promise<string>}
 */
export async function signIn({ origin, email, password, deps }) {
  assertLocalOrigin(origin);
  const base = {
    'Content-Type': 'application/json',
    Accept: 'application/json',
    Origin: origin,
    'User-Agent': SCANNER_USER_AGENT,
  };

  const inviteToken = await readMailbox(deps, 'invite', INVITE_TOKEN_PATTERN);
  const accepted = await deps.post(
    `${origin}/api/v1/auth/invite/accept`,
    { token: inviteToken, newPassword: password },
    { ...base, 'Idempotency-Key': randomUUID() },
  );
  expectSuccess('accept the invite', accepted);

  const signedIn = await deps.post(`${origin}/api/v1/auth/sign-in`, { email, password, keepSignedIn: false }, base);
  expectSuccess('sign in', signedIn);
  const ticket = ticketCookie(signedIn.setCookies);
  if (ticket === null) {
    throw new Error('Could not verify the code: the site set no pending sign-in cookie.');
  }

  const code = await readMailbox(deps, 'code', CODE_PATTERN);
  const verified = await deps.post(
    `${origin}/api/v1/auth/two-factor/verify`,
    { code },
    { ...base, [CSRF_HEADER]: '1', Cookie: ticket },
  );
  expectSuccess('verify the code', verified);

  const body = verified.json;
  if (typeof body !== 'object' || body === null || !('next' in body) || body.next !== 'signed-in') {
    throw new Error('The sign-in did not finish: the site asked for a new password.');
  }
  const session = 'session' in body ? body.session : undefined;
  const token =
    typeof session === 'object' && session !== null && 'accessToken' in session ? session.accessToken : undefined;
  if (typeof token !== 'string' || token.length === 0) {
    throw new Error('The sign-in answer held no access token.');
  }

  const profile = await deps.get(`${origin}${AUTH_CHECK_PATH}`, {
    Accept: 'application/json',
    'User-Agent': SCANNER_USER_AGENT,
    Authorization: `Bearer ${token}`,
  });
  if (profile.status !== 200) {
    throw new Error(
      `The new token does not open ${AUTH_CHECK_PATH}: the site answered ${String(profile.status)}${problemCode(profile.json)}.`,
    );
  }
  return token;
}

/**
 * @param {string} text
 * @returns {unknown} the parsed JSON, or null when the text is not JSON
 */
function parseJson(text) {
  try {
    return JSON.parse(text);
  } catch {
    return null;
  }
}

/**
 * One request to the CI site over TLS that is checked against the given certificate, so nothing is trusted blindly.
 * @param {string} certificate the PEM text of the job's own throwaway certificate
 * @param {'GET' | 'POST'} method
 * @param {string} url
 * @param {Record<string, string>} headers
 * @param {string | null} payload the JSON text to send, or null for no body
 * @returns {Promise<Answer>}
 */
function tlsRequest(certificate, method, url, headers, payload) {
  return new Promise((resolve, reject) => {
    const request = https.request(
      url,
      {
        method,
        ca: certificate,
        headers: payload === null ? headers : { ...headers, 'Content-Length': String(Buffer.byteLength(payload)) },
        timeout: REQUEST_TIMEOUT_MS,
      },
      (response) => {
        response.setEncoding('utf8');
        let text = '';
        response.on('data', (/** @type {string} */ chunk) => {
          text += chunk;
        });
        response.on('end', () => {
          resolve({
            status: response.statusCode ?? 0,
            json: parseJson(text),
            setCookies: response.headers['set-cookie'] ?? [],
          });
        });
      },
    );
    request.on('timeout', () => {
      request.destroy(new Error('timeout'));
    });
    request.on('error', () => {
      reject(new Error('The site did not answer over TLS.'));
    });
    request.end(payload ?? undefined);
  });
}

/**
 * @param {string} certificate the PEM text of the job's own throwaway certificate
 * @returns {Deps['post']}
 */
export function createPost(certificate) {
  return (url, body, headers) => tlsRequest(certificate, 'POST', url, headers, JSON.stringify(body));
}

/**
 * @param {string} certificate the PEM text of the job's own throwaway certificate
 * @returns {Deps['get']}
 */
export function createGet(certificate) {
  return (url, headers) => tlsRequest(certificate, 'GET', url, headers, null);
}

/**
 * The command line. Prints only the access token on stdout; everything else goes to stderr.
 * @param {{ readonly argv: readonly string[], readonly env: Readonly<Record<string, string | undefined>>,
 *   readonly stdout: (text: string) => void, readonly stderr: (text: string) => void,
 *   readonly createDeps: (env: Readonly<Record<string, string | undefined>>, email: string) => Deps }} options
 * @returns {Promise<number>}
 */
export async function runCli({ argv, env, stdout, stderr, createDeps }) {
  /** @type {{ origin?: string, email?: string }} */
  const given = {};
  for (let index = 0; index < argv.length; index += 2) {
    const flag = argv[index];
    const value = argv[index + 1];
    if (
      (flag !== '--origin' && flag !== '--email') ||
      value === undefined ||
      value.length === 0 ||
      given[flag === '--origin' ? 'origin' : 'email'] !== undefined
    ) {
      stderr(USAGE);
      return 1;
    }
    given[flag === '--origin' ? 'origin' : 'email'] = value;
  }
  const { origin, email } = given;
  if (origin === undefined || email === undefined) {
    stderr(USAGE);
    return 1;
  }
  const password = env.ZAP_MANAGER_PASSWORD;
  if (password === undefined || password.length === 0) {
    stderr('Set ZAP_MANAGER_PASSWORD for this process.');
    return 1;
  }

  try {
    assertLocalOrigin(origin);
    const token = await signIn({ origin, email, password, deps: createDeps(env, email) });
    stdout(token);
    return 0;
  } catch (error) {
    stderr(error instanceof Error ? error.message : 'The sign-in failed.');
    return 1;
  }
}

/**
 * The real dependencies: HTTPS with the job's certificate, and the CI mailbox tool.
 * @param {Readonly<Record<string, string | undefined>>} env
 * @param {string} email
 * @returns {Deps}
 */
function realDeps(env, email) {
  const certificatePath = env.ZAP_CI_KESTREL_CERT;
  if (certificatePath === undefined || certificatePath.length === 0) {
    throw new Error('Set ZAP_CI_KESTREL_CERT to the path of the job certificate.');
  }
  const root = fileURLToPath(new URL('../../', import.meta.url));
  const certificate = readFileSync(certificatePath, 'utf8');
  return {
    post: createPost(certificate),
    get: createGet(certificate),
    mailbox: createMailbox({
      email,
      run: (command, args) => {
        try {
          const stdout = execFileSync(command, [...args], {
            cwd: root,
            encoding: 'utf8',
            stdio: ['ignore', 'pipe', 'ignore'],
            timeout: 120_000,
          });
          return { status: 0, stdout };
        } catch (error) {
          const status =
            typeof error === 'object' && error !== null && 'status' in error && typeof error.status === 'number'
              ? error.status
              : 1;
          return { status, stdout: '' };
        }
      },
      sleep: (ms) =>
        new Promise((resolve) => {
          setTimeout(resolve, ms);
        }),
      attempts: 10,
      delayMs: 3000,
    }),
  };
}

const invokedPath = process.argv[1];
if (invokedPath !== undefined && path.resolve(invokedPath) === fileURLToPath(import.meta.url)) {
  process.exitCode = await runCli({
    argv: process.argv.slice(2),
    env: process.env,
    stdout: (text) => {
      process.stdout.write(`${text}\n`);
    },
    stderr: (text) => {
      process.stderr.write(`${text}\n`);
    },
    createDeps: realDeps,
  });
}
