// The admin route guard and the return-path check (D-07, CWE-601; plan 04-25). Redirects come from route loaders, never
// from a <Navigate> element (nuqs #1245).
import { redirect, replace, type LoaderFunctionArgs } from 'react-router';
import { isHttpError } from '@/core/api/errors';
import { isOfflineBoot, OfflineBootError, retryWasPressed } from './offlineBoot';
import { ensureSession, type SessionUser } from './services/session';

export { isOfflineBoot, OfflineBootError };

const ADMIN_HOME = '/admin';
const LOGIN_PATH = '/admin/login';

/**
 * Set once the document's first session check gets a server answer. After that, no signal never shows the offline screen
 * (14 D-29). A timeout, a cancel or any other failure is not an answer (14 D-112).
 */
let bootAnswered = false;

function deviceIsOnline(): boolean {
  return navigator.onLine;
}

/**
 * The session check. At boot (W3, 14 D-15) an offline device or a check with no answer at all (a network failure, not an
 * HTTP status) throws OfflineBootError. A timeout, a cancel and every server answer keep their own error.
 */
async function checkSession(): Promise<SessionUser | null> {
  if (bootAnswered) {
    return ensureSession();
  }
  // After Try Again a stale navigator.onLine must not keep anyone out, so only the first open trusts it.
  if (!retryWasPressed() && !deviceIsOnline()) {
    throw new OfflineBootError();
  }
  try {
    const user = await ensureSession();
    bootAnswered = true;
    return user;
  } catch (error) {
    if (isHttpError(error) && error.kind === 'network') {
      throw new OfflineBootError();
    }
    if (isHttpError(error) && (error.kind === 'http' || error.kind === 'parse')) {
      bootAnswered = true;
    }
    throw error;
  }
}

/** True for a control character or a backslash, which browsers read as a slash. */
function hasUnsafeCharacter(text: string): boolean {
  for (let index = 0; index < text.length; index++) {
    const code = text.charCodeAt(index);
    if (code < 0x20 || code === 0x7f || code === 0x5c) {
      return true;
    }
  }
  return false;
}

/**
 * The path to return to after sign-in, returned exactly as validated. Only a literal path that starts with a single
 * "/" under /admin (and not the sign-in area) is accepted: the path part is checked once decoded, the query and hash are
 * kept as given, so a literal "%25" survives. An encoded start, "//host" and backslash forms give /admin (CWE-601).
 */
export function safeReturnUrl(value: string | null | undefined): string {
  if (value === null || value === undefined || !value.startsWith('/') || value.startsWith('//')) {
    return ADMIN_HOME;
  }
  if (hasUnsafeCharacter(value)) {
    return ADMIN_HOME;
  }
  const path = value.split(/[?#]/)[0] ?? '';
  let decoded: string;
  try {
    decoded = decodeURIComponent(path);
  } catch {
    return ADMIN_HOME;
  }
  // A second layer of encoding would decode to a different path later, so it is refused.
  if (decoded.includes('%') || hasUnsafeCharacter(decoded)) {
    return ADMIN_HOME;
  }
  if (decoded !== ADMIN_HOME && !decoded.startsWith(`${ADMIN_HOME}/`)) {
    return ADMIN_HOME;
  }
  if (decoded.toLowerCase().startsWith(LOGIN_PATH)) {
    return ADMIN_HOME;
  }
  const segments = decoded.split('/');
  if (segments.includes('..') || segments.includes('.')) {
    return ADMIN_HOME;
  }
  return value;
}

/** The loader of the admin layout: boots the session, or sends the visitor to sign in and back. */
export async function requireSessionLoader({ request }: Pick<LoaderFunctionArgs, 'request'>): Promise<SessionUser> {
  const user = await checkSession();
  if (user === null) {
    const { pathname, search } = new URL(request.url);
    // eslint-disable-next-line @typescript-eslint/only-throw-error -- React Router's redirect() is thrown by design.
    throw redirect(`${LOGIN_PATH}?returnUrl=${encodeURIComponent(safeReturnUrl(`${pathname}${search}`))}`);
  }
  return user;
}

/**
 * The loader of the Manager-only routes (Users, Audit Log): the session check first, so a visitor without a session goes
 * to sign-in with the return path, then only the manager role passes. An Admin goes to /admin (USER-08), or to `fallbackPath` when
 * the route names one (Deleted Expenses sends an Admin back to the expenses list, D-07).
 */
export async function requireManagerLoader(
  args: Pick<LoaderFunctionArgs, 'request'>,
  fallbackPath: string = ADMIN_HOME,
): Promise<SessionUser> {
  const user = await requireSessionLoader(args);
  if (user.role !== 'manager') {
    // eslint-disable-next-line @typescript-eslint/only-throw-error -- React Router's redirect() is thrown by design.
    throw redirect(fallbackPath);
  }
  return user;
}

/**
 * The loader of one person's money page (MONEY-03, D-42): only a Manager passes, and an Admin goes to `fallbackPath` (My Money) before any
 * request for the person. The Manager's own id is My Money too, so it is sent there with a replace (the address never joins the history).
 * The comparison ignores case.
 */
export async function requireOtherStaffLoader(
  args: Pick<LoaderFunctionArgs, 'request' | 'params'>,
  fallbackPath: string,
): Promise<SessionUser> {
  const user = await requireManagerLoader(args, fallbackPath);
  if (args.params.userId?.toLowerCase() === user.id.toLowerCase()) {
    // eslint-disable-next-line @typescript-eslint/only-throw-error -- React Router's replace() is thrown by design.
    throw replace(fallbackPath);
  }
  return user;
}

/**
 * The loader of the sign-in routes: a live session goes to the safe return path (/admin without one), so a deep link
 * survives a reload. A failed session check never throws, except the offline boot (W3).
 */
export async function redirectIfSignedInLoader({ request }: Pick<LoaderFunctionArgs, 'request'>): Promise<null> {
  let signedIn = false;
  try {
    signedIn = (await checkSession()) !== null;
  } catch (error) {
    if (isOfflineBoot(error)) {
      throw error;
    }
    // Any other failure counts as no session: the sign-in page must still open.
  }
  if (signedIn) {
    // eslint-disable-next-line @typescript-eslint/only-throw-error -- React Router's redirect() is thrown by design.
    throw redirect(safeReturnUrl(new URL(request.url).searchParams.get('returnUrl')));
  }
  return null;
}

/**
 * The boot check above the sign-in routes (W3). It sits above their in-frame error boundary, so the offline screen takes
 * the whole page and no update banner shows. It shares the session request with redirectIfSignedInLoader and does
 * nothing after the first answer.
 */
export async function offlineBootLoader(): Promise<null> {
  if (bootAnswered) {
    return null;
  }
  try {
    await checkSession();
  } catch (error) {
    if (isOfflineBoot(error)) {
      throw error;
    }
  }
  return null;
}
