// @vitest-environment node
// Pins the sign-in of the signed-in CI ZAP scan (SEC-05, 14 D-04, D-36). signIn() walks the real flow a person walks: the invite
// token from the CI mailbox tool, set the password, sign in, the emailed code from the tool, verify the code. No token is minted.
// A step that does not answer 2xx fails with a plain message that names the step and never holds the password, the invite
// token, the code, the pending-login cookie or the access token. The command line prints only the access token.
import { describe, expect, it } from 'vitest';
import { assertLocalOrigin, createMailbox, runCli, signIn } from './zap-signin.mjs';
import { SCANNER_USER_AGENT } from './zap-requests.mjs';

const ORIGIN = 'https://localhost:7028';
const EMAIL = 'zap-manager@example.test';
const PASSWORD = 'fake-pass-0123456789abcdef-Aa1!';
const INVITE_TOKEN = 'fakeInviteToken_0123456789-abcdefghijklmnopq';
const CODE = '246810';
const TICKET = 'fake-ticket-value-abc123';
const ACCESS_TOKEN = 'fake.access.token-value';
const SECRETS = [PASSWORD, INVITE_TOKEN, CODE, TICKET, ACCESS_TOKEN];
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;

interface Call {
  readonly kind: 'post' | 'get' | 'mailbox';
  readonly url?: string;
  readonly body?: unknown;
  readonly headers?: Record<string, string>;
  readonly mailboxKind?: string;
}

interface Answer {
  readonly status: number;
  readonly json?: unknown;
  readonly setCookies?: readonly string[];
}

function fakeDeps(overrides: { answers?: Record<string, Answer>; mailbox?: Record<string, string> } = {}) {
  const calls: Call[] = [];
  const answers: Record<string, Answer> = {
    '/api/v1/auth/invite/accept': { status: 204 },
    '/api/v1/auth/sign-in': {
      status: 200,
      json: { resendAfterSeconds: 60 },
      setCookies: [`__Secure-csps_2fa=${TICKET}; path=/api/v1/auth; secure; samesite=strict; httponly`],
    },
    '/api/v1/auth/two-factor/verify': {
      status: 200,
      json: { next: 'signed-in', reason: null, session: { accessToken: ACCESS_TOKEN, user: { email: EMAIL } } },
      setCookies: ['__Secure-csps_rt=fake-refresh; path=/api/v1/auth; secure'],
    },
    '/api/v1/profile': { status: 200, json: { email: EMAIL } },
    ...overrides.answers,
  };
  const mailbox: Record<string, string> = { invite: INVITE_TOKEN, code: CODE, ...overrides.mailbox };
  const deps = {
    post: (url: string, body: unknown, headers: Record<string, string>) => {
      calls.push({ kind: 'post', url, body, headers });
      const answer = answers[new URL(url).pathname] ?? { status: 404 };
      return Promise.resolve({ status: answer.status, json: answer.json ?? null, setCookies: answer.setCookies ?? [] });
    },
    get: (url: string, headers: Record<string, string>) => {
      calls.push({ kind: 'get', url, headers });
      const answer = answers[new URL(url).pathname] ?? { status: 404 };
      return Promise.resolve({ status: answer.status, json: answer.json ?? null, setCookies: answer.setCookies ?? [] });
    },
    mailbox: (kind: string) => {
      calls.push({ kind: 'mailbox', mailboxKind: kind });
      return Promise.resolve(mailbox[kind] ?? '');
    },
  };
  return { deps, calls };
}

async function failure(deps: ReturnType<typeof fakeDeps>['deps']): Promise<string> {
  try {
    await signIn({ origin: ORIGIN, email: EMAIL, password: PASSWORD, deps });
  } catch (error) {
    return error instanceof Error ? error.message : String(error);
  }
  throw new Error('signIn was expected to fail');
}

describe('signIn', () => {
  it('walks invite, accept, sign-in, code, verify, profile in this order and returns the access token', async () => {
    const { deps, calls } = fakeDeps();
    const token = await signIn({ origin: ORIGIN, email: EMAIL, password: PASSWORD, deps });
    expect(token).toBe(ACCESS_TOKEN);
    expect(
      calls.map((call) =>
        call.kind === 'mailbox'
          ? `mailbox ${call.mailboxKind ?? ''}`
          : `${call.kind} ${new URL(call.url ?? '').pathname}`,
      ),
    ).toEqual([
      'mailbox invite',
      'post /api/v1/auth/invite/accept',
      'post /api/v1/auth/sign-in',
      'mailbox code',
      'post /api/v1/auth/two-factor/verify',
      'get /api/v1/profile',
    ]);
  });

  it('opens /api/v1/profile once with the new token and the scanner user agent before it returns the token (14 D-161)', async () => {
    const { deps, calls } = fakeDeps();
    expect(await signIn({ origin: ORIGIN, email: EMAIL, password: PASSWORD, deps })).toBe(ACCESS_TOKEN);
    const gets = calls.filter((call) => call.kind === 'get');
    expect(gets).toHaveLength(1);
    expect(gets[0]?.url).toBe(`${ORIGIN}/api/v1/profile`);
    expect(gets[0]?.headers).toEqual({
      Authorization: `Bearer ${ACCESS_TOKEN}`,
      Accept: 'application/json',
      'User-Agent': SCANNER_USER_AGENT,
    });
  });

  it.each([401, 403, 204, 302])(
    'a profile answer of %i fails with a plain message naming the path and status, never the token (14 D-161)',
    async (status) => {
      const { deps } = fakeDeps({
        answers: { '/api/v1/profile': { status, json: { code: 'auth.sample-code', detail: ACCESS_TOKEN } } },
      });
      const message = await failure(deps);
      expect(message).toContain('/api/v1/profile');
      expect(message).toContain(String(status));
      expect(message).toContain('auth.sample-code');
      for (const secret of SECRETS) {
        expect(message).not.toContain(secret);
      }
    },
  );

  it('sends the invite token and the password to accept, with an Idempotency-Key and the scanner user agent', async () => {
    const { deps, calls } = fakeDeps();
    await signIn({ origin: ORIGIN, email: EMAIL, password: PASSWORD, deps });
    const accept = calls.find((call) => call.url?.endsWith('/invite/accept'));
    expect(accept?.body).toEqual({ token: INVITE_TOKEN, newPassword: PASSWORD });
    expect(accept?.headers?.['Idempotency-Key']).toMatch(GUID);
    expect(accept?.headers?.['User-Agent']).toBe(SCANNER_USER_AGENT);
    expect(accept?.headers?.['Content-Type']).toBe('application/json');
  });

  it('signs in with a browser-session choice, and sends the code with the pending-login cookie and the anti-CSRF header', async () => {
    const { deps, calls } = fakeDeps();
    await signIn({ origin: ORIGIN, email: EMAIL, password: PASSWORD, deps });
    const signInCall = calls.find((call) => call.url?.endsWith('/auth/sign-in'));
    expect(signInCall?.body).toEqual({ email: EMAIL, password: PASSWORD, keepSignedIn: false });
    expect(signInCall?.headers?.['Idempotency-Key']).toBeUndefined();

    const verify = calls.find((call) => call.url?.endsWith('/two-factor/verify'));
    expect(verify?.body).toEqual({ code: CODE });
    expect(verify?.headers?.['X-CSPS-CSRF']).toBe('1');
    expect(verify?.headers?.Cookie).toBe(`__Secure-csps_2fa=${TICKET}`);
    expect(verify?.headers?.['User-Agent']).toBe(SCANNER_USER_AGENT);
  });

  it('every request goes to the one origin', async () => {
    const { deps, calls } = fakeDeps();
    await signIn({ origin: ORIGIN, email: EMAIL, password: PASSWORD, deps });
    for (const call of calls.filter((entry) => entry.kind === 'post')) {
      expect(call.url?.startsWith(`${ORIGIN}/api/v1/auth/`)).toBe(true);
    }
    for (const call of calls.filter((entry) => entry.kind === 'get')) {
      expect(call.url?.startsWith(`${ORIGIN}/api/v1/`)).toBe(true);
    }
  });

  it.each([
    ['accept the invite', '/api/v1/auth/invite/accept', 400],
    ['sign in', '/api/v1/auth/sign-in', 401],
    ['verify the code', '/api/v1/auth/two-factor/verify', 403],
  ])(
    'a non-2xx answer at "%s" fails with a plain message naming the step and no secret',
    async (step, path, status) => {
      const { deps } = fakeDeps({
        answers: { [path]: { status, json: { code: 'auth.sample-code', detail: `echo ${PASSWORD}` } } },
      });
      const message = await failure(deps);
      expect(message).toContain(step);
      expect(message).toContain(String(status));
      for (const secret of SECRETS) {
        expect(message).not.toContain(secret);
      }
    },
  );

  it('adds the problem code when it is a plain machine code, and never any other body text', async () => {
    const { deps } = fakeDeps({
      answers: {
        '/api/v1/auth/invite/accept': {
          status: 422,
          json: { code: 'auth.breach-check-unavailable', detail: PASSWORD },
        },
      },
    });
    const message = await failure(deps);
    expect(message).toContain('auth.breach-check-unavailable');
    expect(message).not.toContain(PASSWORD);

    const odd = fakeDeps({
      answers: { '/api/v1/auth/invite/accept': { status: 400, json: { code: `bad code ${PASSWORD}` } } },
    });
    const oddMessage = await failure(odd.deps);
    expect(oddMessage).not.toContain(PASSWORD);
    expect(oddMessage).not.toContain('bad code');
  });

  it('stops at the first failure, so a refused accept never reaches sign-in', async () => {
    const { deps, calls } = fakeDeps({ answers: { '/api/v1/auth/invite/accept': { status: 404 } } });
    await failure(deps);
    expect(calls.filter((call) => call.url?.endsWith('/auth/sign-in'))).toHaveLength(0);
    expect(calls.filter((call) => call.kind === 'mailbox' && call.mailboxKind === 'code')).toHaveLength(0);
  });

  it('fails when sign-in sets no pending-login cookie', async () => {
    const { deps } = fakeDeps({ answers: { '/api/v1/auth/sign-in': { status: 200, json: {}, setCookies: [] } } });
    expect(await failure(deps)).toContain('cookie');
  });

  it('fails when the code step asks for a new password instead of signing in', async () => {
    const { deps } = fakeDeps({
      answers: {
        '/api/v1/auth/two-factor/verify': {
          status: 200,
          json: { next: 'set-new-password', reason: 'temporary', session: null },
        },
      },
    });
    const message = await failure(deps);
    expect(message).toContain('new password');
    for (const secret of SECRETS) {
      expect(message).not.toContain(secret);
    }
  });

  it('fails when a signed-in answer holds no access token', async () => {
    const { deps } = fakeDeps({
      answers: { '/api/v1/auth/two-factor/verify': { status: 200, json: { next: 'signed-in', session: {} } } },
    });
    expect(await failure(deps)).toContain('access token');
  });

  it.each([
    ['invite', { invite: '' }],
    ['invite', { invite: 'has space and is wrong' }],
    ['code', { code: '12345' }],
    ['code', { code: 'abcdef' }],
  ])('an unusable %s value from the mailbox fails without printing the value', async (_kind, mailbox) => {
    const { deps } = fakeDeps({ mailbox });
    const message = await failure(deps);
    for (const value of Object.values(mailbox)) {
      if (value.length > 0) {
        expect(message).not.toContain(value);
      }
    }
    expect(message).toMatch(/mailbox/);
  });

  it('refuses any origin that is not https://localhost:<port>, before anything is sent', async () => {
    const { deps, calls } = fakeDeps();
    await expect(signIn({ origin: 'https://example.test', email: EMAIL, password: PASSWORD, deps })).rejects.toThrow(
      /localhost/,
    );
    expect(calls).toHaveLength(0);
  });
});

describe('assertLocalOrigin', () => {
  it('accepts only https://localhost:<port>', () => {
    expect(() => {
      assertLocalOrigin('https://localhost:7028');
    }).not.toThrow();
    for (const origin of [
      'http://localhost:7028',
      'https://localhost',
      'https://example.test:7028',
      'https://localhost:7028/x',
      'https://127.0.0.1:7028',
      '',
    ]) {
      expect(() => {
        assertLocalOrigin(origin);
      }).toThrow(/localhost/);
    }
  });
});

describe('createMailbox', () => {
  const sleeps: number[] = [];
  const sleep = (ms: number) => {
    sleeps.push(ms);
    return Promise.resolve();
  };

  it('runs the CI mailbox tool without a shell, with the address and kind, and returns its last line', async () => {
    const seen: { command: string; args: readonly string[] }[] = [];
    const mailbox = createMailbox({
      email: EMAIL,
      run: (command, args) => {
        seen.push({ command, args });
        return { status: 0, stdout: `warning line\n${CODE}\n` };
      },
      sleep,
      attempts: 3,
      delayMs: 10,
    });
    expect(await mailbox('code')).toBe(CODE);
    expect(seen).toHaveLength(1);
    expect(seen[0]?.command).toBe('dotnet');
    expect(seen[0]?.args).toEqual(
      expect.arrayContaining(['--project', 'tools/Csps.CiMailbox', '--no-build', '--to', EMAIL, '--kind', 'code']),
    );
  });

  it('tries again while the tool says there is nothing yet, then gives up with a plain message', async () => {
    sleeps.length = 0;
    let runs = 0;
    const mailbox = createMailbox({
      email: EMAIL,
      run: () => {
        runs += 1;
        return runs < 3 ? { status: 1, stdout: '' } : { status: 0, stdout: INVITE_TOKEN };
      },
      sleep,
      attempts: 4,
      delayMs: 7,
    });
    expect(await mailbox('invite')).toBe(INVITE_TOKEN);
    expect(runs).toBe(3);
    expect(sleeps).toEqual([7, 7]);

    const never = createMailbox({
      email: EMAIL,
      run: () => ({ status: 1, stdout: '' }),
      sleep,
      attempts: 2,
      delayMs: 1,
    });
    await expect(never('code')).rejects.toThrow(/mailbox/);
  });

  it('an error never repeats the tool output', async () => {
    const mailbox = createMailbox({
      email: EMAIL,
      run: () => ({ status: 2, stdout: `Refused ${CODE}` }),
      sleep,
      attempts: 1,
      delayMs: 1,
    });
    const message = await mailbox('code').then(
      () => '',
      (error: unknown) => (error instanceof Error ? error.message : String(error)),
    );
    expect(message).not.toContain(CODE);
    expect(message).toContain('2');
  });
});

describe('runCli', () => {
  function cli(args: readonly string[], env: Record<string, string | undefined>, answer?: () => Promise<string>) {
    const out: string[] = [];
    const err: string[] = [];
    const { deps } = fakeDeps();
    return runCli({
      argv: args,
      env,
      stdout: (text) => out.push(text),
      stderr: (text) => err.push(text),
      createDeps: answer === undefined ? () => deps : () => ({ ...deps, mailbox: answer }),
    }).then((status) => ({ status, out, err }));
  }

  const ARGS = ['--origin', ORIGIN, '--email', EMAIL];

  it('prints only the access token on stdout and nothing on stderr', async () => {
    const { status, out, err } = await cli(ARGS, { ZAP_MANAGER_PASSWORD: PASSWORD });
    expect(status).toBe(0);
    expect(out).toEqual([ACCESS_TOKEN]);
    expect(err).toEqual([]);
  });

  it('a missing password variable is a usage error that prints nothing on stdout', async () => {
    const { status, out, err } = await cli(ARGS, {});
    expect(status).toBe(1);
    expect(out).toEqual([]);
    expect(err.join('\n')).toContain('ZAP_MANAGER_PASSWORD');
  });

  it('a bad or missing argument is a usage error that prints nothing on stdout', async () => {
    for (const args of [
      [],
      ['--origin', ORIGIN],
      ['--email', EMAIL],
      ['--origin', ORIGIN, '--email', EMAIL, '--extra', 'x'],
      ['--origin', 'https://example.test', '--email', EMAIL],
    ]) {
      const { status, out, err } = await cli(args, { ZAP_MANAGER_PASSWORD: PASSWORD });
      expect(status).toBe(1);
      expect(out).toEqual([]);
      expect(err.join('\n')).toMatch(/Usage|localhost/);
    }
  });

  it('a refused profile check exits 1, prints nothing on stdout and names the path and status without any secret (14 D-161)', async () => {
    const out: string[] = [];
    const err: string[] = [];
    const { deps } = fakeDeps({ answers: { '/api/v1/profile': { status: 401, json: { detail: ACCESS_TOKEN } } } });
    const status = await runCli({
      argv: ARGS,
      env: { ZAP_MANAGER_PASSWORD: PASSWORD },
      stdout: (text) => out.push(text),
      stderr: (text) => err.push(text),
      createDeps: () => deps,
    });
    expect(status).toBe(1);
    expect(out).toEqual([]);
    expect(err.join('\n')).toContain('/api/v1/profile');
    expect(err.join('\n')).toContain('401');
    for (const secret of SECRETS) {
      expect(err.join('\n')).not.toContain(secret);
    }
  });

  it('a failed step exits 1 with the plain message on stderr and no secret anywhere', async () => {
    const { status, out, err } = await cli(ARGS, { ZAP_MANAGER_PASSWORD: PASSWORD }, () =>
      Promise.reject(new Error('The mailbox gave no invite.')),
    );
    expect(status).toBe(1);
    expect(out).toEqual([]);
    expect(err.join('\n')).toContain('mailbox');
    for (const secret of SECRETS) {
      expect(err.join('\n')).not.toContain(secret);
    }
  });
});
