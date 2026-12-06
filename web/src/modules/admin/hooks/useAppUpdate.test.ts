// The app update store (PERF-06; 14 D-12, D-33): one registration per page load, one update check an hour at most, and no
// UI or log line when the worker cannot register. Each test loads a fresh store and a fresh stub (the store is module state).
import { act, renderHook, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

type Store = typeof import('./useAppUpdate');
type Stub = typeof import('@/test/pwaRegisterStub');

const HOUR = 60 * 60 * 1000;

let store: Store;
let stub: Stub;
let now = 1_000_000;
let visibility: DocumentVisibilityState = 'visible';

/** A registration whose `update()` is counted. */
function fakeRegistration(update: () => Promise<void> = () => Promise.resolve()) {
  const calls = vi.fn(update);
  return { registration: { update: calls } as unknown as ServiceWorkerRegistration, calls };
}

/** Starts the store and waits for the stub to see the registration call. */
async function startAndRegister(): Promise<void> {
  store.appUpdateStore.start();
  await waitFor(() => {
    expect(stub.registerCalls).toHaveLength(1);
  });
}

function showPage(state: DocumentVisibilityState): void {
  visibility = state;
  document.dispatchEvent(new Event('visibilitychange'));
}

beforeEach(async () => {
  vi.resetModules();
  now = 1_000_000;
  visibility = 'visible';
  vi.spyOn(Date, 'now').mockImplementation(() => now);
  Object.defineProperty(document, 'visibilityState', { configurable: true, get: () => visibility });
  stub = await import('@/test/pwaRegisterStub');
  store = await import('./useAppUpdate');
});

afterEach(() => {
  Reflect.deleteProperty(document, 'visibilityState');
});

describe('appUpdateStore.start', () => {
  it('registers once, with immediate set and the three callbacks, however often it starts', async () => {
    store.appUpdateStore.start();
    store.appUpdateStore.start();
    await waitFor(() => {
      expect(stub.registerCalls).toHaveLength(1);
    });
    store.appUpdateStore.start();
    await Promise.resolve();
    expect(stub.registerCalls).toHaveLength(1);
    const options = stub.registerCalls[0];
    expect(options?.immediate).toBe(true);
    expect(options?.onNeedRefresh).toBeTypeOf('function');
    expect(options?.onRegisteredSW).toBeTypeOf('function');
    expect(options?.onNeedReload).toBeTypeOf('function');
  });

  it('starts with nothing waiting and nothing pending', () => {
    expect(store.appUpdateStore.getSnapshot()).toEqual({ waiting: false, pending: false });
  });

  it('marks an update as waiting and tells subscribers, once', async () => {
    await startAndRegister();
    const listener = vi.fn();
    const unsubscribe = store.appUpdateStore.subscribe(listener);
    const before = store.appUpdateStore.getSnapshot();
    stub.registerCalls[0]?.onNeedRefresh?.();
    expect(store.appUpdateStore.getSnapshot()).toEqual({ waiting: true, pending: false });
    expect(store.appUpdateStore.getSnapshot()).not.toBe(before);
    expect(listener).toHaveBeenCalledTimes(1);
    stub.registerCalls[0]?.onNeedRefresh?.();
    expect(listener).toHaveBeenCalledTimes(1);
    unsubscribe();
    expect(store.appUpdateStore.getSnapshot()).toBe(store.appUpdateStore.getSnapshot());
  });

  it('gives the page no notice and logs nothing when the plugin throws', async () => {
    stub.failRegisterWith(new Error('no worker here'));
    const listener = vi.fn();
    store.appUpdateStore.subscribe(listener);
    const before = store.appUpdateStore.getSnapshot();
    store.appUpdateStore.start();
    await new Promise((resolve) => setTimeout(resolve, 20));
    expect(store.appUpdateStore.getSnapshot()).toBe(before);
    expect(listener).not.toHaveBeenCalled();
    store.appUpdateStore.checkNow();
  });

  it('tries the registration again on the next start after a failed one, with still one page listener (IN-07)', async () => {
    const add = vi.spyOn(document, 'addEventListener');
    stub.failRegisterWith(new Error('chunk did not load'));
    store.appUpdateStore.start();
    await new Promise((resolve) => setTimeout(resolve, 20));
    expect(stub.registerCalls).toHaveLength(0);

    stub.failRegisterWith(null);
    await startAndRegister();
    store.appUpdateStore.start();
    await new Promise((resolve) => setTimeout(resolve, 20));

    expect(stub.registerCalls).toHaveLength(1);
    expect(add.mock.calls.filter(([type]) => type === 'visibilitychange')).toHaveLength(1);
  });

  it('keeps working when the registration is missing', async () => {
    await startAndRegister();
    stub.registerCalls[0]?.onRegisteredSW?.('/sw.js', undefined);
    expect(() => {
      store.appUpdateStore.checkNow();
    }).not.toThrow();
  });

  it('ignores a registration error without any notice', async () => {
    await startAndRegister();
    const before = store.appUpdateStore.getSnapshot();
    stub.registerCalls[0]?.onRegisterError?.(new Error('blocked'));
    expect(store.appUpdateStore.getSnapshot()).toBe(before);
  });
});

describe('the update check (14 D-33)', () => {
  it('checks once when the registration arrives, and not again within the hour', async () => {
    await startAndRegister();
    const { registration, calls } = fakeRegistration();
    stub.registerCalls[0]?.onRegisteredSW?.('/sw.js', registration);
    expect(calls).toHaveBeenCalledTimes(1);
    now += HOUR - 1;
    store.appUpdateStore.checkNow();
    showPage('hidden');
    showPage('visible');
    expect(calls).toHaveBeenCalledTimes(1);
  });

  it('checks again when the page comes back to the front after an hour', async () => {
    await startAndRegister();
    const { registration, calls } = fakeRegistration();
    stub.registerCalls[0]?.onRegisteredSW?.('/sw.js', registration);
    now += HOUR;
    showPage('visible');
    expect(calls).toHaveBeenCalledTimes(2);
    now += HOUR - 1;
    showPage('visible');
    expect(calls).toHaveBeenCalledTimes(2);
  });

  it('does not check while the page is in the background', async () => {
    await startAndRegister();
    const { registration, calls } = fakeRegistration();
    stub.registerCalls[0]?.onRegisteredSW?.('/sw.js', registration);
    now += 2 * HOUR;
    showPage('hidden');
    expect(calls).toHaveBeenCalledTimes(1);
  });

  it('swallows a failed check (offline) and tries again only after the hour', async () => {
    await startAndRegister();
    const { registration, calls } = fakeRegistration(() => Promise.reject(new Error('offline')));
    stub.registerCalls[0]?.onRegisteredSW?.('/sw.js', registration);
    await new Promise((resolve) => setTimeout(resolve, 20));
    expect(calls).toHaveBeenCalledTimes(1);
    expect(store.appUpdateStore.getSnapshot()).toEqual({ waiting: false, pending: false });
    now += HOUR - 1;
    showPage('visible');
    expect(calls).toHaveBeenCalledTimes(1);
    now += 1;
    showPage('visible');
    expect(calls).toHaveBeenCalledTimes(2);
  });

  it('swallows a check that throws at once', async () => {
    await startAndRegister();
    const { registration, calls } = fakeRegistration(() => {
      throw new Error('gone');
    });
    expect(() => {
      stub.registerCalls[0]?.onRegisteredSW?.('/sw.js', registration);
    }).not.toThrow();
    expect(calls).toHaveBeenCalledTimes(1);
  });

  it('adds one listener for the page coming back, however often it starts', () => {
    const add = vi.spyOn(document, 'addEventListener');
    store.appUpdateStore.start();
    store.appUpdateStore.start();
    const listeners = add.mock.calls.filter(([type]) => type === 'visibilitychange');
    expect(listeners).toHaveLength(1);
  });
});

describe('reload (14 D-14): only the tab where Reload was pressed reloads', () => {
  /** A started store with a fake page reload; `waiting` says whether the registration has a worker waiting. */
  async function startedStore(waiting = true) {
    const reloadPage = vi.fn();
    const own = store.createAppUpdateStore({ reloadPage });
    own.start();
    await waitFor(() => {
      expect(stub.registerCalls).toHaveLength(1);
    });
    const options = stub.registerCalls[0];
    const registration = {
      update: () => Promise.resolve(),
      waiting: waiting ? ({} as ServiceWorker) : null,
    } as unknown as ServiceWorkerRegistration;
    options?.onRegisteredSW?.('/sw.js', registration);
    options?.onNeedRefresh?.();
    return { own, reloadPage, options };
  }

  afterEach(() => {
    vi.useRealTimers();
  });

  it('goes pending, asks the waiting version to take over and reloads this tab once it has', async () => {
    const { own, reloadPage, options } = await startedStore();

    own.reload();

    expect(own.getSnapshot()).toEqual({ waiting: true, pending: true });
    expect(stub.updateCalls.count).toBe(1);
    expect(reloadPage).not.toHaveBeenCalled();
    options?.onNeedReload?.();
    expect(reloadPage).toHaveBeenCalledTimes(1);
  });

  it('ignores more presses while pending', async () => {
    const { own } = await startedStore();

    own.reload();
    own.reload();

    expect(stub.updateCalls.count).toBe(1);
  });

  it('does not reload when another tab pressed Reload, and the banner stays', async () => {
    const { own, reloadPage, options } = await startedStore();

    options?.onNeedReload?.();

    expect(reloadPage).not.toHaveBeenCalled();
    expect(own.getSnapshot()).toEqual({ waiting: true, pending: false });
  });

  it('reloads this tab at once when nothing is waiting any more', async () => {
    const { own, reloadPage } = await startedStore(false);

    own.reload();

    expect(reloadPage).toHaveBeenCalledTimes(1);
    expect(stub.updateCalls.count).toBe(0);
  });

  it('reloads this tab at once when there is no registration', () => {
    const reloadPage = vi.fn();
    const own = store.createAppUpdateStore({ reloadPage, initial: { waiting: true } });

    own.reload();

    expect(reloadPage).toHaveBeenCalledTimes(1);
  });

  it('goes back to Reload 5 seconds after the press, and a takeover after that still reloads this tab once (WR-02)', async () => {
    const { own, reloadPage, options } = await startedStore();
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });

    own.reload();
    vi.advanceTimersByTime(4999);
    expect(own.getSnapshot().pending).toBe(true);
    vi.advanceTimersByTime(1);

    expect(own.getSnapshot()).toEqual({ waiting: true, pending: false });
    options?.onNeedReload?.();
    expect(reloadPage).toHaveBeenCalledTimes(1);
    options?.onNeedReload?.();
    expect(reloadPage).toHaveBeenCalledTimes(1);
  });

  it('starts from the given snapshot, for the showcase demos', () => {
    const own = store.createAppUpdateStore({ reloadPage: vi.fn(), initial: { waiting: true, pending: true } });

    expect(own.getSnapshot()).toEqual({ waiting: true, pending: true });
  });
});

describe('useAppUpdate', () => {
  it('starts the store once, however many components use it, and returns the snapshot', async () => {
    const first = renderHook(() => store.useAppUpdate());
    const second = renderHook(() => store.useAppUpdate());
    await waitFor(() => {
      expect(stub.registerCalls).toHaveLength(1);
    });
    expect(first.result.current).toEqual({ waiting: false, pending: false });
    act(() => {
      stub.registerCalls[0]?.onNeedRefresh?.();
    });
    expect(first.result.current.waiting).toBe(true);
    expect(second.result.current.waiting).toBe(true);
  });
});
