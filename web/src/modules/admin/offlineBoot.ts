// SPEC-GAP: OfflineCard
// The offline boot error (W3, 14 D-15): the admin loaders throw it when a document opens with no signal, and the admin
// root boundaries show the offline screen for it. A file of its own, so a boundary can check it without the session code.

/** The document's first session check found no signal: the device is offline, or no answer came at all. */
export class OfflineBootError extends Error {
  constructor() {
    super('The staff app opened with no signal.');
    this.name = 'OfflineBootError';
  }
}

export function isOfflineBoot(error: unknown): boolean {
  return error instanceof OfflineBootError;
}

let retryPressed = false;

/** Try Again was pressed: from then on the boot check asks the server even when navigator.onLine reads false (WR-02). */
export function markRetry(): void {
  retryPressed = true;
}

export function retryWasPressed(): boolean {
  return retryPressed;
}
