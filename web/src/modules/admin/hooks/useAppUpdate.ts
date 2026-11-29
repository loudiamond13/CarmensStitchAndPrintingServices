// The staff app's worker and its update state (PERF-06; 14 D-12, D-33, D-42). One module-level store, because the worker is
// registered once per page load, and both admin layouts share it. Only the admin layouts call useAppUpdate, and the
// plugin's register module is loaded with a dynamic import inside start(), so it lands in an admin chunk and no public
// page carries worker code (the budget bans it there). The store side owns the registration; the page side
// (useAppUpdate) starts it and reads the snapshot. A worker that cannot register changes nothing on screen.
import { useEffect, useSyncExternalStore } from 'react';

/** What the app knows about its version. */
export interface AppUpdateSnapshot {
  /** A newer version has installed and waits for a reload. */
  readonly waiting: boolean;
  /** A reload was asked for and has not finished. */
  readonly pending: boolean;
}

/** An update check runs at most this often (14 D-33). */
const CHECK_EVERY_MS = 60 * 60 * 1000;

let snapshot: AppUpdateSnapshot = { waiting: false, pending: false };
let started = false;
let listening = false;
let registration: ServiceWorkerRegistration | undefined;
let lastCheck: number | null = null;
const listeners = new Set<() => void>();

function publish(next: AppUpdateSnapshot): void {
  if (next.waiting === snapshot.waiting && next.pending === snapshot.pending) {
    return;
  }
  snapshot = next;
  for (const listener of listeners) {
    listener();
  }
}

/** Asks the browser to look for a new worker, unless one was asked for in the last hour. A failed check changes nothing. */
function checkNow(): void {
  if (registration === undefined) {
    return;
  }
  const now = Date.now();
  if (lastCheck !== null && now - lastCheck < CHECK_EVERY_MS) {
    return;
  }
  lastCheck = now;
  try {
    registration.update().catch(() => undefined);
  } catch {
    // An update that throws at once is treated like one that fails: the app keeps the version it has.
  }
}

function onVisibilityChange(): void {
  if (document.visibilityState === 'visible') {
    checkNow();
  }
}

function start(): void {
  if (started) {
    return;
  }
  started = true;
  if (!listening) {
    listening = true;
    document.addEventListener('visibilitychange', onVisibilityChange);
  }
  import('virtual:pwa-register')
    .then(({ registerSW }) => {
      registerSW({
        immediate: true,
        onNeedRefresh: () => {
          publish({ ...snapshot, waiting: true });
        },
        onRegisteredSW: (_url, registered) => {
          registration = registered;
          checkNow();
        },
        // Plan 14-23 decides what a reload does, so that only the tab that asked for it reloads. Until then none does.
        onNeedReload: () => undefined,
        onRegisterError: () => undefined,
      });
    })
    .catch(() => {
      // The chunk did not load or the plugin threw: the next layout mount tries again.
      started = false;
    });
}

export const appUpdateStore = {
  subscribe: (listener: () => void): (() => void) => {
    listeners.add(listener);
    return () => {
      listeners.delete(listener);
    };
  },
  getSnapshot: (): AppUpdateSnapshot => snapshot,
  start,
  checkNow,
};

/** The page side: starts the worker once and returns what the app knows about an update. */
export function useAppUpdate(): AppUpdateSnapshot {
  useEffect(() => {
    appUpdateStore.start();
  }, []);
  return useSyncExternalStore(appUpdateStore.subscribe, appUpdateStore.getSnapshot);
}
