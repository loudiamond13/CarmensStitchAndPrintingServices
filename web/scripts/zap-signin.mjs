// @ts-check
// Stub for the RED commit (plan 14-19): every export exists and does nothing useful yet.
/** @param {string} _origin */
export function assertLocalOrigin(_origin) {}

/** @param {object} _options */
export function createMailbox(_options) {
  return () => Promise.resolve('');
}

/** @param {object} _options */
export function signIn(_options) {
  return Promise.resolve('');
}

/** @param {object} _options */
export function runCli(_options) {
  return Promise.resolve(0);
}
