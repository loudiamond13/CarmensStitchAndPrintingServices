// A stand-in for the plugin's virtual:pwa-register (14 D-12, PERF-06). The plugin is off in test mode, so Vitest aliases
// the module to this file. It records each call and hands the test the options, so a test can fire the callbacks. It
// is also the no-op the development and parity builds use, where no worker is built.

/** The options the store passes; only the callbacks the tests fire are typed. */
export interface RegisterOptions {
  immediate?: boolean;
  onNeedRefresh?: () => void;
  onNeedReload?: () => void;
  onRegisteredSW?: (url: string, registration: ServiceWorkerRegistration | undefined) => void;
  onRegisterError?: (error: unknown) => void;
}

/** Every call of registerSW since the last reset, oldest first. */
export const registerCalls: RegisterOptions[] = [];

/** How often the update function registerSW returned was called since the last reset. */
export const updateCalls = { count: 0 };

let failure: Error | null = null;

/** The next calls throw this error, as a broken plugin would; `null` goes back to working. */
export function failRegisterWith(error: Error | null): void {
  failure = error;
}

export function resetRegisterStub(): void {
  registerCalls.length = 0;
  updateCalls.count = 0;
  failure = null;
}

export function registerSW(options: RegisterOptions = {}): () => Promise<void> {
  if (failure !== null) {
    throw failure;
  }
  registerCalls.push(options);
  return () => {
    updateCalls.count += 1;
    return Promise.resolve();
  };
}
