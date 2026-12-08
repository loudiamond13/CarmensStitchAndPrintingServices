// @ts-check
// The one static gate (QUAL-02): `npm run verify` runs each step below in order and stops at the first failure with
// that step's exit code. Plan 02-06 added the npm license gate and the third-party notices drift check after the build;
// plan 02-33 added the budget build right after build, so the bundle budgets are measured in both topologies (production,
// then the dev-route budget build with the admin route; PERF-01, docs/web/budgets.md). Before the first step it clears the
// Vitest module cache (14 D-73).
import { spawnSync } from 'node:child_process';
import { rmSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

// Vitest 5's file-system module cache (`experimental.fsModuleCache`, on by default) keeps a stale file list, so a new
// test or scenario file was not seen until it was deleted. The path is fixed here, never taken from input.
export const VITEST_CACHE = path.join(
  path.dirname(fileURLToPath(import.meta.url)),
  '..',
  'node_modules',
  '.vitest-cache',
);

const CACHE_ADVICE =
  'Close other test runs and editors that use web/node_modules/.vitest-cache, then run npm run verify again.';

/**
 * The reason in the one-line message when the cache could not be cleared.
 * @param {unknown} error
 * @returns {string}
 */
function cacheFailure(error) {
  const code = typeof error === 'object' && error !== null && 'code' in error ? String(error.code) : '';
  if (code === 'EBUSY' || code === 'EPERM') {
    return `(${code}): a file in it is in use.`;
  }
  return `(${error instanceof Error ? error.message : String(error)}).`;
}

/** npm script names, run in this order. */
export const STEPS = Object.freeze([
  'typecheck',
  'lint',
  'format:check',
  'test:coverage',
  'build',
  'build:budget',
  'license:check',
  'notices:check',
]);

/**
 * @typedef {(command: string, args: readonly string[], options: { stdio: 'inherit' }) => { status: number | null }} Spawner
 * @typedef {(target: string, options: { recursive: boolean, force: boolean, maxRetries: number, retryDelay: number }) => void} Remover
 */

/**
 * Runs every step through `node <npm-cli.js> run <step>`. Windows cannot spawn the npm .cmd shim without a shell
 * (L-22), so the step runs on this Node binary with npm's own JS entry, which npm passes in npm_execpath.
 * @param {Spawner} [spawn]
 * @param {Readonly<Record<string, string | undefined>>} [env]
 * @param {Remover} [remove]
 * @returns {number} 0 when every step passed, otherwise the exit code of the first failing step (1 for a signal).
 */
export function run(spawn = spawnSync, env = process.env, remove = rmSync) {
  const npmCli = env.npm_execpath;
  if (npmCli === undefined || npmCli === '') {
    process.stderr.write('verify: npm_execpath is not set. Start the pipeline with `npm run verify`.\n');
    return 1;
  }
  // Node retries EBUSY and EPERM itself. If the cache stays locked, stop: a stale cache can hide a new test file.
  try {
    remove(VITEST_CACHE, { recursive: true, force: true, maxRetries: 3, retryDelay: 200 });
  } catch (error) {
    process.stderr.write(`verify: could not clear the Vitest cache ${cacheFailure(error)} ${CACHE_ADVICE}\n`);
    return 1;
  }
  process.stdout.write('Cleared the Vitest cache (node_modules/.vitest-cache).\n');
  for (const step of STEPS) {
    const result = spawn(process.execPath, [npmCli, 'run', step], { stdio: 'inherit' });
    const status = result.status ?? 1;
    if (status !== 0) {
      process.stderr.write(`verify: ${step} failed with exit code ${String(status)}.\n`);
      return status;
    }
  }
  return 0;
}

const invokedPath = process.argv[1];
if (invokedPath !== undefined && path.resolve(invokedPath) === fileURLToPath(import.meta.url)) {
  process.exitCode = run();
}
