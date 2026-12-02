// @vitest-environment node
// Pins the order of the one static gate (QUAL-02): typecheck, lint, format, tests with coverage, the build, the budget
// build (plan 02-33), then the two npm supply-chain gates (license gate, notices drift check; plan 02-06). The pipeline
// stops at the first failing step and returns that step's exit code. Before the first step it clears the Vitest module
// cache (14 D-73), and only that one folder.
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { run, STEPS, VITEST_CACHE } from './verify.mjs';

interface SpawnCall {
  readonly command: string;
  readonly args: readonly string[];
  readonly stdio: unknown;
}

/** A fake spawnSync that answers each call with the next planned exit status and records what was run. */
function fakeSpawner(statuses: readonly (number | null)[]) {
  const calls: SpawnCall[] = [];
  const spawn = (command: string, args: readonly string[], options: { stdio?: unknown }) => {
    calls.push({ command, args, stdio: options.stdio });
    const status = statuses[calls.length - 1];
    return { status: status === undefined ? 0 : status };
  };
  return { calls, spawn };
}

const npmCli = 'C:/tools/npm/bin/npm-cli.js';

const webDirectory = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');

// A remover that keeps the real cache, which the running Vitest is using.
const keepCache = (): void => undefined;

beforeEach(() => {
  vi.spyOn(process.stdout, 'write').mockImplementation(() => true);
});

describe('verify pipeline', () => {
  it('runs typecheck, lint, format:check, test:coverage, build, build:budget, license:check and notices:check in that order', () => {
    expect(STEPS).toEqual([
      'typecheck',
      'lint',
      'format:check',
      'test:coverage',
      'build',
      'build:budget',
      'license:check',
      'notices:check',
    ]);
  });

  it('runs every step through node and npm-cli.js with inherited output, and returns 0 when all pass', () => {
    const { calls, spawn } = fakeSpawner(STEPS.map(() => 0));

    expect(run(spawn, { npm_execpath: npmCli }, keepCache)).toBe(0);

    expect(calls.map((c) => c.args)).toEqual(STEPS.map((step) => [npmCli, 'run', step]));
    expect(calls.every((c) => c.command === process.execPath && c.stdio === 'inherit')).toBe(true);
  });

  it('stops at the first failing step and returns its exit code', () => {
    const { calls, spawn } = fakeSpawner([0, 3, 0, 0, 0]);
    const stderr = vi.spyOn(process.stderr, 'write').mockImplementation(() => true);

    expect(run(spawn, { npm_execpath: npmCli }, keepCache)).toBe(3);

    expect(calls.map((c) => c.args[2])).toEqual(['typecheck', 'lint']);
    expect(stderr).toHaveBeenCalledWith(expect.stringContaining('lint failed with exit code 3'));
  });

  it('treats a step killed by a signal (no exit status) as a failure', () => {
    const { calls, spawn } = fakeSpawner([null]);
    vi.spyOn(process.stderr, 'write').mockImplementation(() => true);

    expect(run(spawn, { npm_execpath: npmCli }, keepCache)).toBe(1);
    expect(calls).toHaveLength(1);
  });

  it('fails with a clear message and runs nothing when it is not started through npm run verify', () => {
    const { calls, spawn } = fakeSpawner([0]);
    const stderr = vi.spyOn(process.stderr, 'write').mockImplementation(() => true);

    expect(run(spawn, {}, keepCache)).toBe(1);

    expect(calls).toEqual([]);
    expect(stderr).toHaveBeenCalledWith(expect.stringContaining('npm run verify'));
  });

  it('clears exactly web/node_modules/.vitest-cache, once, before the first step, and says so (14 D-73)', () => {
    const events: string[] = [];
    const remove = vi.fn((target: string, options: { recursive: boolean; force: boolean }) => {
      events.push(`remove ${target} ${String(options.recursive)} ${String(options.force)}`);
    });
    const spawn = (_command: string, args: readonly string[]) => {
      events.push(`run ${String(args[2])}`);
      return { status: 0 };
    };
    const stdout = vi.spyOn(process.stdout, 'write').mockImplementation(() => true);

    expect(run(spawn, { npm_execpath: npmCli }, remove)).toBe(0);

    expect(VITEST_CACHE).toBe(path.join(webDirectory, 'node_modules', '.vitest-cache'));
    expect(remove).toHaveBeenCalledTimes(1);
    expect(events).toEqual([`remove ${VITEST_CACHE} true true`, ...STEPS.map((step) => `run ${step}`)]);
    expect(stdout).toHaveBeenCalledWith('Cleared the Vitest cache (node_modules/.vitest-cache).\n');
  });

  it('clears nothing when it is not started through npm run verify', () => {
    const remove = vi.fn();
    vi.spyOn(process.stderr, 'write').mockImplementation(() => true);

    expect(run(fakeSpawner([0]).spawn, {}, remove)).toBe(1);
    expect(remove).not.toHaveBeenCalled();
  });
});
