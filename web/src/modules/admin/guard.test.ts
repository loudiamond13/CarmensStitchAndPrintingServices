// The admin route guard and the return-path check (D-07, CWE-601, plan 04-25).
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { HttpError } from '@/core/api/errors';
import { redirectIfSignedInLoader, requireManagerLoader, requireSessionLoader, safeReturnUrl } from './guard';

type HttpErrorInit = ConstructorParameters<typeof HttpError>[0];

const ensureSession = vi.fn();
vi.mock('./services/session', () => ({ ensureSession: (): unknown => ensureSession() }));

const user = { id: 'u1', email: 'carmen@example.ph', name: 'Carmen Reyes', role: 'manager' } as const;
const adminUser = { id: 'u2', email: 'lito@example.ph', name: 'Lito Santos', role: 'admin' } as const;

function args(url: string) {
  return { request: new Request(`http://localhost${url}`), params: {}, context: undefined } as never;
}

async function thrown(run: () => unknown): Promise<unknown> {
  try {
    await run();
  } catch (error) {
    return error;
  }
  return undefined;
}

beforeEach(() => {
  ensureSession.mockReset();
});

describe('safeReturnUrl (D-07)', () => {
  it.each([
    '/admin',
    '/admin/orders',
    '/admin/orders?page=2',
    '/admin/sessions',
    '/admin/users?q=50%25',
    '/admin/orders#top',
  ])('keeps %s exactly as given', (value) => {
    expect(safeReturnUrl(value)).toBe(value);
  });

  it.each([
    ['null', null],
    ['undefined', undefined],
    ['empty', ''],
    ['the login page', '/admin/login'],
    ['a login sub page', '/admin/login/verify'],
    ['an absolute URL', 'https://evil.example/admin'],
    ['a protocol-relative URL', '//evil.example'],
    ['a backslash host', '/\\evil.example'],
    ['an encoded slash at the start', '%2Fadmin%2Forders'],
    ['an encoded protocol-relative start', '%2F%2Fevil.example'],
    ['an encoded double slash after /admin is not a host', '/%2F%2Fevil.example'],
    ['a double-encoded percent in the path', '/admin/50%2525'],
    ['an encoded dot-dot segment', '/admin/%2e%2e/x'],
    ['a dot-dot segment', '/admin/../x'],
    ['a javascript URL', 'javascript:alert(1)'],
    ['a control character', '/admin\u0000x'],
    ['an encoded control character', '/admin/%00x'],
    ['an encoded backslash', '/admin%5Cx'],
    ['a path outside /admin', '/public'],
    ['a relative path', 'admin/orders'],
    ['the prefix without a segment boundary', '/administrator'],
    ['a malformed percent escape', '/admin/%E0%A4%A'],
    ['a double-encoded login', '/admin/%256Cogin'],
  ])('falls back to /admin for %s', (_name, value) => {
    expect(safeReturnUrl(value)).toBe('/admin');
  });
});

describe('requireSessionLoader', () => {
  it('returns the session user when there is a session', async () => {
    ensureSession.mockResolvedValue(user);

    await expect(requireSessionLoader(args('/admin/orders'))).resolves.toBe(user);
  });

  it('redirects to the sign-in page with the encoded return path when there is no session', async () => {
    ensureSession.mockResolvedValue(null);

    const response = await thrown(() => requireSessionLoader(args('/admin/orders?page=2')));

    expect(response).toBeInstanceOf(Response);
    expect((response as Response).status).toBe(302);
    expect((response as Response).headers.get('Location')).toBe('/admin/login?returnUrl=%2Fadmin%2Forders%3Fpage%3D2');
  });

  it('lets a failed session check reach the error screen instead of sending a signed-in person to sign in', async () => {
    ensureSession.mockRejectedValue(new Error('server is down'));

    await expect(requireSessionLoader(args('/admin/orders'))).rejects.toThrow('server is down');
  });
});

describe('redirectIfSignedInLoader', () => {
  it('redirects a live session to /admin', async () => {
    ensureSession.mockResolvedValue(user);

    const response = await thrown(() => redirectIfSignedInLoader(args('/admin/login')));

    expect((response as Response).headers.get('Location')).toBe('/admin');
  });

  it('redirects a live session to the safe return path, so a deep link survives a reload', async () => {
    ensureSession.mockResolvedValue(user);

    const response = await thrown(() =>
      redirectIfSignedInLoader(args('/admin/login?returnUrl=%2Fadmin%2Forders%2F123%3Ftab%3Dpayments')),
    );

    expect((response as Response).headers.get('Location')).toBe('/admin/orders/123?tab=payments');
  });

  it.each(['https://evil.example/admin', '//evil.example', '/public', '/admin/login'])(
    'ignores the unsafe return path %s',
    async (returnUrl) => {
      ensureSession.mockResolvedValue(user);

      const response = await thrown(() =>
        redirectIfSignedInLoader(args(`/admin/login?returnUrl=${encodeURIComponent(returnUrl)}`)),
      );

      expect((response as Response).headers.get('Location')).toBe('/admin');
    },
  );

  it('lets an anonymous visitor through', async () => {
    ensureSession.mockResolvedValue(null);

    await expect(redirectIfSignedInLoader(args('/admin/login'))).resolves.toBeNull();
  });

  it('never throws when the session check fails', async () => {
    ensureSession.mockRejectedValue(new Error('network'));

    await expect(redirectIfSignedInLoader(args('/admin/login'))).resolves.toBeNull();
  });
});

describe('requireManagerLoader (USER-08)', () => {
  it('returns the user when the role is manager', async () => {
    ensureSession.mockResolvedValue(user);

    await expect(requireManagerLoader(args('/admin/users'))).resolves.toBe(user);
  });

  it('sends an Admin to /admin', async () => {
    ensureSession.mockResolvedValue(adminUser);

    const response = await thrown(() => requireManagerLoader(args('/admin/users')));

    expect(response).toBeInstanceOf(Response);
    expect((response as Response).status).toBe(302);
    expect((response as Response).headers.get('Location')).toBe('/admin');
  });

  it('sends an Admin to the fallback path when the route names one (D-07: Deleted Expenses goes back to the list)', async () => {
    ensureSession.mockResolvedValue(adminUser);

    const response = await thrown(() => requireManagerLoader(args('/admin/expenses/deleted'), '/admin/expenses'));

    expect(response).toBeInstanceOf(Response);
    expect((response as Response).status).toBe(302);
    expect((response as Response).headers.get('Location')).toBe('/admin/expenses');
  });

  it('still returns the Manager and still sends a visitor without a session to sign-in when a fallback is named', async () => {
    ensureSession.mockResolvedValue(user);
    await expect(requireManagerLoader(args('/admin/expenses/deleted'), '/admin/expenses')).resolves.toBe(user);

    ensureSession.mockResolvedValue(null);
    const response = await thrown(() => requireManagerLoader(args('/admin/expenses/deleted'), '/admin/expenses'));

    expect((response as Response).headers.get('Location')).toBe('/admin/login?returnUrl=%2Fadmin%2Fexpenses%2Fdeleted');
  });

  it('sends a visitor without a session to sign-in with the return path, not to /admin (session check first)', async () => {
    ensureSession.mockResolvedValue(null);

    const response = await thrown(() => requireManagerLoader(args('/admin/users?page=2')));

    expect((response as Response).headers.get('Location')).toBe('/admin/login?returnUrl=%2Fadmin%2Fusers%3Fpage%3D2');
  });

  it('lets a failed session check reach the error screen', async () => {
    ensureSession.mockRejectedValue(new Error('server is down'));

    await expect(requireManagerLoader(args('/admin/users'))).rejects.toThrow('server is down');
  });
});

// W3, 14 D-15, D-29: only the document's first session check can show the offline screen, so each test loads a fresh guard.
describe('the offline boot check (W3)', () => {
  let guard: typeof import('./guard');
  let boot: typeof import('./offlineBoot');
  let errors: typeof import('@/core/api/errors');

  function goOffline(): void {
    vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(false);
  }

  /** An HttpError of the fresh module graph, so the fresh guard recognises it. */
  function httpError(init: HttpErrorInit): Error {
    return new errors.HttpError(init);
  }

  beforeEach(async () => {
    vi.resetModules();
    guard = await import('./guard');
    boot = await import('./offlineBoot');
    errors = await import('@/core/api/errors');
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('requireSessionLoader shows the offline screen when the device is offline, and asks nothing', async () => {
    goOffline();

    const error = await thrown(() => guard.requireSessionLoader(args('/admin/orders')));

    expect(error).toBeInstanceOf(guard.OfflineBootError);
    expect(guard.isOfflineBoot(error)).toBe(true);
    expect(ensureSession).not.toHaveBeenCalled();
  });

  it('after Try Again the check asks the server even when the device still reports offline (WR-02)', async () => {
    goOffline();
    expect(guard.isOfflineBoot(await thrown(() => guard.requireSessionLoader(args('/admin/orders'))))).toBe(true);
    expect(ensureSession).not.toHaveBeenCalled();

    boot.markRetry();
    ensureSession.mockRejectedValueOnce(httpError({ kind: 'network' }));
    expect(guard.isOfflineBoot(await thrown(() => guard.requireSessionLoader(args('/admin/orders'))))).toBe(true);
    ensureSession.mockResolvedValueOnce(user);
    await expect(guard.requireSessionLoader(args('/admin/orders'))).resolves.toBe(user);
    expect(ensureSession).toHaveBeenCalledTimes(2);
  });

  it('requireSessionLoader shows the offline screen when the first check gets no answer at all', async () => {
    ensureSession.mockRejectedValue(httpError({ kind: 'network' }));

    const error = await thrown(() => guard.requireSessionLoader(args('/admin/orders')));

    expect(guard.isOfflineBoot(error)).toBe(true);
  });

  it.each<[string, HttpErrorInit]>([
    ['a 503 answer', { kind: 'http', status: 503 }],
    ['a 500 answer', { kind: 'http', status: 500 }],
    ['an answer it cannot read', { kind: 'parse' }],
    ['a timeout', { kind: 'timeout' }],
    ['a cancelled request', { kind: 'aborted' }],
  ])('requireSessionLoader keeps the error screen for %s', async (_name, init) => {
    const failure = httpError(init);
    ensureSession.mockRejectedValue(failure);

    const error = await thrown(() => guard.requireSessionLoader(args('/admin/orders')));

    expect(error).toBe(failure);
    expect(guard.isOfflineBoot(error)).toBe(false);
  });

  it('a check after an offline boot runs again, so Try Again opens the page once there is an answer', async () => {
    ensureSession.mockRejectedValueOnce(httpError({ kind: 'network' })).mockResolvedValueOnce(user);

    expect(guard.isOfflineBoot(await thrown(() => guard.requireSessionLoader(args('/admin/orders'))))).toBe(true);
    await expect(guard.requireSessionLoader(args('/admin/orders'))).resolves.toBe(user);
  });

  it('after the first answer, a lost signal never shows the offline screen (14 D-29)', async () => {
    ensureSession.mockResolvedValueOnce(user);
    await guard.requireSessionLoader(args('/admin/orders'));

    goOffline();
    ensureSession.mockResolvedValueOnce(user);
    await expect(guard.requireSessionLoader(args('/admin/users'))).resolves.toBe(user);

    const failure = httpError({ kind: 'network' });
    ensureSession.mockRejectedValueOnce(failure);
    expect(await thrown(() => guard.requireSessionLoader(args('/admin/users')))).toBe(failure);
  });

  it.each<[string, HttpErrorInit]>([
    ['a 503 answer', { kind: 'http', status: 503 }],
    ['an answer it cannot read', { kind: 'parse' }],
  ])('%s at boot also counts as the first answer', async (_name, init) => {
    ensureSession.mockRejectedValueOnce(httpError(init));
    await thrown(() => guard.requireSessionLoader(args('/admin/orders')));

    const failure = httpError({ kind: 'network' });
    ensureSession.mockRejectedValueOnce(failure);
    expect(await thrown(() => guard.requireSessionLoader(args('/admin/orders')))).toBe(failure);
  });

  it.each<[string, HttpErrorInit | null]>([
    ['a timeout', { kind: 'timeout' }],
    ['a cancelled request', { kind: 'aborted' }],
    ['a failure that is not an HttpError', null],
  ])(
    '%s at boot is not an answer, so a later check with no answer still shows the offline screen (14 D-112)',
    async (_name, init) => {
      const failure = init === null ? new Error('lock failed') : httpError(init);
      ensureSession.mockRejectedValueOnce(failure);
      expect(await thrown(() => guard.requireSessionLoader(args('/admin/orders')))).toBe(failure);

      ensureSession.mockRejectedValueOnce(httpError({ kind: 'network' }));
      expect(guard.isOfflineBoot(await thrown(() => guard.requireSessionLoader(args('/admin/orders'))))).toBe(true);
    },
  );

  it('a timeout on the sign-in page opens the form, and a later check with no answer still shows the offline screen (14 D-112)', async () => {
    ensureSession.mockRejectedValueOnce(httpError({ kind: 'timeout' }));
    await expect(guard.redirectIfSignedInLoader(args('/admin/login'))).resolves.toBeNull();

    ensureSession.mockRejectedValueOnce(httpError({ kind: 'network' }));
    expect(guard.isOfflineBoot(await thrown(() => guard.offlineBootLoader()))).toBe(true);
  });

  it('redirectIfSignedInLoader shows the offline screen when the device is offline', async () => {
    goOffline();

    expect(guard.isOfflineBoot(await thrown(() => guard.redirectIfSignedInLoader(args('/admin/login'))))).toBe(true);
    expect(ensureSession).not.toHaveBeenCalled();
  });

  it('redirectIfSignedInLoader shows the offline screen when the first check gets no answer at all', async () => {
    ensureSession.mockRejectedValue(httpError({ kind: 'network' }));

    expect(guard.isOfflineBoot(await thrown(() => guard.redirectIfSignedInLoader(args('/admin/login'))))).toBe(true);
  });

  it.each<[string, HttpErrorInit | null]>([
    ['a 503 answer', { kind: 'http', status: 503 }],
    ['a timeout', { kind: 'timeout' }],
    ['any other failure', null],
  ])('redirectIfSignedInLoader still opens the sign-in page for %s', async (_name, init) => {
    ensureSession.mockRejectedValue(init === null ? new Error('network') : httpError(init));

    await expect(guard.redirectIfSignedInLoader(args('/admin/login'))).resolves.toBeNull();
  });

  it('redirectIfSignedInLoader never shows the offline screen after the first answer (14 D-29)', async () => {
    ensureSession.mockResolvedValueOnce(null);
    await guard.redirectIfSignedInLoader(args('/admin/login'));

    goOffline();
    ensureSession.mockRejectedValueOnce(httpError({ kind: 'network' }));
    await expect(guard.redirectIfSignedInLoader(args('/admin/forgot-password'))).resolves.toBeNull();
  });

  it('offlineBootLoader shows the offline screen on the same two conditions and does nothing after the first answer', async () => {
    goOffline();
    expect(guard.isOfflineBoot(await thrown(() => guard.offlineBootLoader()))).toBe(true);

    vi.restoreAllMocks();
    ensureSession.mockRejectedValueOnce(httpError({ kind: 'network' }));
    expect(guard.isOfflineBoot(await thrown(() => guard.offlineBootLoader()))).toBe(true);

    ensureSession.mockRejectedValueOnce(httpError({ kind: 'http', status: 503 }));
    await expect(guard.offlineBootLoader()).resolves.toBeNull();

    goOffline();
    await expect(guard.offlineBootLoader()).resolves.toBeNull();
    expect(ensureSession).toHaveBeenCalledTimes(2);
  });

  it('isOfflineBoot is true only for the offline boot error', () => {
    expect(guard.isOfflineBoot(new guard.OfflineBootError())).toBe(true);
    expect(guard.isOfflineBoot(httpError({ kind: 'network' }))).toBe(false);
    expect(guard.isOfflineBoot(new Error('offline'))).toBe(false);
    expect(guard.isOfflineBoot(null)).toBe(false);
  });
});
