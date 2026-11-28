// @ts-check
// Stub for the RED commit (plan 14-19): every export exists and does nothing useful yet.
export const SCANNER_USER_AGENT = '';
export const AUTH_CHECK_PATH = '';
export const REQUESTOR_MARKER = '';

/** @param {unknown} _openapi */
export function getOperations(_openapi) {
  return /** @type {{ path: string, requestPath: string, method: string }[]} */ ([]);
}

/** @param {readonly { path: string, requestPath: string, method: string }[]} _operations @param {string} _origin */
export function toRequestorJob(_operations, _origin) {
  return '';
}

/** @param {string} template @param {readonly { path: string, requestPath: string, method: string }[]} _operations @param {string} _origin */
export function renderPlan(template, _operations, _origin) {
  return template;
}

/** @param {readonly string[]} _args @param {object} _io @param {string} _origin */
export function runCli(_args, _io, _origin) {
  return 0;
}
