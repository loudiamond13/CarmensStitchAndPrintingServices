// The staff app's worker and its update state (PERF-06; 14 D-12, D-14, D-33, D-42). One module-level store, because the
// worker is registered once per page load, and both admin layouts share it. Only the admin layouts call useAppUpdate, and
// the plugin's register module is loaded with a dynamic import inside start(), so it lands in an admin chunk and no
// public page carries worker code (the budget bans it there). The store side owns the registration; the page side
// (useAppUpdate) starts it and reads the snapshot. A worker that cannot register changes nothing on screen.
// The app never reloads by itself (14 D-14): a new version takes over every open tab at once, so a tab reloads only when
// Reload was pressed in it.
import { useEffect, useSyncExternalStore } from 'react';
import type { registerSW as RegisterSW } from 'virtual:pwa-register';

/** What the app knows about its version. */
export interface AppUpdateSnapshot {
  /** A newer version has installed and waits for a reload. */
  readonly waiting: boolean;
  /** A reload was asked for and has not finished. */
  readonly pending: boolean;
}

export interface AppUpdateStore {
  readonly subscribe: (listener: () => void) => () => void;
  readonly getSnapshot: () => AppUpdateSnapshot;
  /** Registers the worker, once. */
  readonly start: () => void;
  /** Looks for a new version, at most once an hour. */
  readonly checkNow: () => void;
  /** Brings the waiting version to this tab (the Reload button). */
  readonly reload: () => void;
}

export interface AppUpdateStoreOptions {
  /** Reloads this tab; the browser's reload by default. */
  readonly reloadPage?: () => void;
  /** The first snapshot (the showcase demos). */
  readonly initial?: Partial<AppUpdateSnapshot>;
}

/** An update check runs at most this often (14 D-33). */
const CHECK_EVERY_MS = 60 * 60 * 1000;

/** A Reload that has not left the page by then (a cancelled leave prompt) shows Reload again (UI-SPEC W2). */
const PENDING_RESET_MS = 5000;

function browserReload(): void {
  window.location.reload();
}

export function createAppUpdateStore({
  reloadPage = browserReload,
  initial,
}: AppUpdateStoreOptions = {}): AppUpdateStore {
  let snapshot: AppUpdateSnapshot = { waiting: false, pending: false, ...initial };
  let started = false;
  let listening = false;
  let registration: ServiceWorkerRegistration | undefined;
  let updateWorker: ReturnType<typeof RegisterSW> | undefined;
  let lastCheck: number | null = null;
  // Set by a Reload pressed in this tab; the takeover that follows uses it up.
  let reloadAsked = false;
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
        updateWorker = registerSW({
          immediate: true,
          onNeedRefresh: () => {
            publish({ ...snapshot, waiting: true });
          },
          onRegisteredSW: (_url, registered) => {
            registration = registered;
            checkNow();
          },
          // The new version now runs every tab; only the one where Reload was pressed reloads.
          onNeedReload: () => {
            if (reloadAsked) {
              reloadAsked = false;
              reloadPage();
            }
          },
          onRegisterError: () => undefined,
        });
      })
      .catch(() => {
        // The chunk did not load or the plugin threw: the next layout mount tries again.
        started = false;
      });
  }

  function reload(): void {
    if (snapshot.pending) {
      return;
    }
    publish({ ...snapshot, pending: true });
    // Only the button look resets: a slow takeover after this still reloads this tab.
    window.setTimeout(() => {
      publish({ ...snapshot, pending: false });
    }, PENDING_RESET_MS);
    if (updateWorker === undefined || !registration?.waiting) {
      // Nothing waits any more (another tab already took the new version): a plain reload brings it.
      reloadAsked = false;
      reloadPage();
      return;
    }
    reloadAsked = true;
    updateWorker().catch(() => undefined);
  }

  return {
    subscribe: (listener) => {
      listeners.add(listener);
      return () => {
        listeners.delete(listener);
      };
    },
    getSnapshot: () => snapshot,
    start,
    checkNow,
    reload,
  };
}

export const appUpdateStore = createAppUpdateStore();

/** The page side: starts the worker once and returns what the app knows about an update. */
export function useAppUpdate(): AppUpdateSnapshot {
  useEffect(() => {
    appUpdateStore.start();
  }, []);
  return useSyncExternalStore(appUpdateStore.subscribe, appUpdateStore.getSnapshot);
}
