// @ts-check
// `node web/scripts/zap-requests.mjs [--print-count]` (SEC-05, 14 D-04, D-36): builds the request list of the signed-in CI ZAP
// scan (.github/workflows/zap.yml) from the committed OpenAPI snapshot. Only GET operations under /api/v1 are listed, so the
// scanner can never send a POST, PUT, PATCH or DELETE, never reach /api/testing and never leave /api/v1. A path parameter gets a
// fixed fake value by its schema (uuid, integer or text) and no optional query parameter is ever guessed. The list goes into the
// plan template .github/zap/ci-signed-in-plan.yaml and the finished plan is written to artifacts/zap-plan/. The plan holds no
// secret: each request names the token as ${ZAP_ACCESS_TOKEN}, filled in from the scanner's own environment. `--print-count`
// prints the number of operations only.
// Node built-ins only.
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

/** 14 D-06: the one scanner user agent, so Visitor Stats does not count the scan. */
export const SCANNER_USER_AGENT = 'Mozilla/5.0 (compatible; OWASP-ZAP/2.17.0; CSPS security scan)';

/** The CI site the scanner talks to. */
export const ORIGIN = 'https://localhost:7028';

/**
 * The signed-in check: the signed-in user's own profile answers 200 only with a valid Bearer token. The scan fails when it does
 * not, so a scanner that sends no token is never counted as clean.
 */
export const AUTH_CHECK_PATH = '/api/v1/profile';

/**
 * The environment variable that holds the access token inside the scanner. The plan names it as ${...}, which ZAP fills in when
 * it reads the plan, so the token is never written in the plan.
 */
export const ACCESS_TOKEN_VARIABLE = 'ZAP_ACCESS_TOKEN';

/** The one line of the plan template that is replaced by the requestor job. */
export const REQUESTOR_MARKER =
  '# The requestor job is written here by web/scripts/zap-requests.mjs when the scan runs.';

const API_PREFIX = '/api/v1/';
const UUID_VALUE = '00000000-0000-4000-8000-000000000000';
const ORIGIN_PATTERN = /^https:\/\/localhost:\d{1,5}$/;
const PLAIN_PATH = /^\/api\/v1\/[A-Za-z0-9._~/-]+$/;

/**
 * @typedef {{ readonly path: string, readonly requestPath: string, readonly method: string }} Operation
 * @typedef {{ readonly snapshotPath: string, readonly templatePath: string, readonly outputPath: string,
 *   readonly readText: (file: string) => string, readonly writeText: (file: string, text: string) => void,
 *   readonly print: (text: string) => void }} CliIo
 */

/**
 * The parts of an OpenAPI document this script reads. Anything else in the file is ignored.
 * @typedef {{ readonly name?: unknown, readonly in?: unknown, readonly schema?: { readonly type?: unknown, readonly format?: unknown } | null }} Parameter
 * @typedef {{ readonly parameters?: unknown, readonly get?: { readonly parameters?: unknown } | null }} PathItem
 * @typedef {{ readonly paths?: Readonly<Record<string, PathItem | null>> | null }} Document
 */

/**
 * @param {unknown} value
 * @returns {Document}
 */
function readDocument(value) {
  return typeof value === 'object' && value !== null && !Array.isArray(value) ? /** @type {Document} */ (value) : {};
}

/**
 * @param {unknown} value
 * @returns {readonly Parameter[]}
 */
function parametersOf(value) {
  return Array.isArray(value) ? /** @type {readonly Parameter[]} */ (value) : [];
}

/**
 * The fake value for one path parameter, chosen by its schema.
 * @param {Parameter | undefined} parameter
 * @returns {string}
 */
function fakeValue(parameter) {
  const schema = parameter?.schema;
  if (schema?.format === 'uuid') {
    return UUID_VALUE;
  }
  const type = Array.isArray(schema?.type) ? /** @type {unknown[]} */ (schema.type)[0] : schema?.type;
  return type === 'integer' || type === 'number' ? '1' : 'test';
}

/**
 * Every GET operation under /api/v1 in an OpenAPI document, sorted by path, with its path parameters filled in.
 * @param {unknown} openapi the parsed openapi.v1.json
 * @returns {Operation[]}
 */
export function getOperations(openapi) {
  const paths = readDocument(openapi).paths ?? {};
  /** @type {Operation[]} */
  const operations = [];
  for (const [route, item] of Object.entries(paths)) {
    if (!route.startsWith(API_PREFIX) || item === null || typeof item.get !== 'object' || item.get === null) {
      continue;
    }
    const declared = [...parametersOf(item.parameters), ...parametersOf(item.get.parameters)];
    const requestPath = route.replace(/\{([^}]+)\}/g, (_match, name) =>
      fakeValue(declared.find((entry) => entry.name === name && entry.in === 'path')),
    );
    operations.push({ path: route, requestPath, method: 'GET' });
  }
  return operations.sort((left, right) => (left.path < right.path ? -1 : left.path > right.path ? 1 : 0));
}

/**
 * @param {string} origin
 */
function assertOrigin(origin) {
  if (!ORIGIN_PATTERN.test(origin)) {
    throw new Error('The scan origin must be https://localhost:<port>.');
  }
}

/**
 * The requestor job of the plan: one passive GET request per operation, each naming the scanner. Refuses anything that is not
 * a plain GET path under /api/v1, whatever the caller passes.
 * @param {readonly Operation[]} operations
 * @param {string} origin
 * @returns {string} the YAML of the job, indented as a list item of `jobs:`
 */
export function toRequestorJob(operations, origin) {
  assertOrigin(origin);
  const lines = ['  - type: requestor', '    requests:'];
  for (const operation of operations) {
    if (operation.method !== 'GET') {
      throw new Error('Only GET requests may be scanned.');
    }
    if (!PLAIN_PATH.test(operation.requestPath) || operation.requestPath.includes('..')) {
      throw new Error('Only plain paths under /api/v1 may be scanned.');
    }
    lines.push(
      `      - url: ${origin}${operation.requestPath}`,
      `        name: ${JSON.stringify(`GET ${operation.path}`)}`,
      '        method: GET',
      '        headers:',
      `          - ${JSON.stringify(`User-Agent: ${SCANNER_USER_AGENT}`)}`,
      `          - ${JSON.stringify(`Authorization: Bearer \${${ACCESS_TOKEN_VARIABLE}}`)}`,
    );
    if (operation.requestPath === AUTH_CHECK_PATH) {
      lines.push('        responseCode: 200');
    }
  }
  return lines.join('\n');
}

/**
 * The finished plan: the template with the requestor job where the marker line was.
 * @param {string} template
 * @param {readonly Operation[]} operations
 * @param {string} origin
 * @returns {string}
 */
export function renderPlan(template, operations, origin) {
  const lines = template.split('\n');
  const index = lines.findIndex((line) => line.trim() === REQUESTOR_MARKER);
  if (index < 0) {
    throw new Error('The plan template has no requestor marker line.');
  }
  lines.splice(index, 1, toRequestorJob(operations, origin));
  return lines.join('\n');
}

/**
 * The command line. Prints plain lines through `io.print` and returns the exit code.
 * @param {readonly string[]} args
 * @param {CliIo} io
 * @param {string} origin
 * @returns {number}
 */
export function runCli(args, io, origin) {
  const printCount = args.length === 1 && args[0] === '--print-count';
  if (args.length > 0 && !printCount) {
    io.print('Usage: node web/scripts/zap-requests.mjs [--print-count]');
    return 1;
  }

  const operations = getOperations(JSON.parse(io.readText(io.snapshotPath)));
  if (operations.length === 0) {
    io.print('The snapshot has no GET operation under /api/v1, so there is nothing to scan.');
    return 1;
  }
  if (!operations.some((operation) => operation.requestPath === AUTH_CHECK_PATH)) {
    io.print(`The list has no ${AUTH_CHECK_PATH}, the request that proves the scanner is signed in.`);
    return 1;
  }

  if (printCount) {
    io.print(String(operations.length));
    return 0;
  }
  io.writeText(io.outputPath, renderPlan(io.readText(io.templatePath), operations, origin));
  io.print(`${String(operations.length)} GET requests written to the signed-in plan.`);
  return 0;
}

const invokedPath = process.argv[1];
if (invokedPath !== undefined && path.resolve(invokedPath) === fileURLToPath(import.meta.url)) {
  const outputPath = fileURLToPath(new URL('../../artifacts/zap-plan/ci-signed-in-plan.yaml', import.meta.url));
  process.exitCode = runCli(
    process.argv.slice(2),
    {
      snapshotPath: fileURLToPath(new URL('../../tools/openapi-gen/openapi.v1.json', import.meta.url)),
      templatePath: fileURLToPath(new URL('../../.github/zap/ci-signed-in-plan.yaml', import.meta.url)),
      outputPath,
      readText: (file) => readFileSync(file, 'utf8'),
      writeText: (file, text) => {
        mkdirSync(path.dirname(file), { recursive: true });
        writeFileSync(file, text);
      },
      print: (text) => {
        process.stdout.write(`${text}\n`);
      },
    },
    ORIGIN,
  );
}
