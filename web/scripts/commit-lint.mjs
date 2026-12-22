// @ts-check
// Conventional Commits check (OPS-01). The pull request title (it becomes the squash commit on main) and every non-merge
// commit subject in BASE_SHA..HEAD_SHA must read `type(scope)!: summary`, or be a git `Revert "..."` subject. Inputs arrive
// through env (never inline in the workflow, CWE-77): PR_TITLE, BASE_SHA, HEAD_SHA. Node built-ins only: the job runs this
// file without `npm ci`. Exit 0 all good, 1 an offending subject, 2 the range could not be read. The only exception is a
// commit the owner listed by its full id in LISTED_COMMITS (14 D-159): it is skipped and the skip is logged.
import { spawnSync } from 'node:child_process';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

export const CONVENTIONAL_TYPES = Object.freeze([
  'feat',
  'fix',
  'docs',
  'style',
  'refactor',
  'perf',
  'test',
  'build',
  'ci',
  'chore',
  'revert',
]);

/** @typedef {{ readonly sha: string, readonly reason: string }} ListedCommit */

/** Commits skipped by full id, each with an owner ruling. Add one only on the owner's instruction. */
export const LISTED_COMMITS = Object.freeze(
  /** @type {readonly ListedCommit[]} */ ([
    Object.freeze({
      sha: 'd1bbe4ae895894f7bcb10dfbe858585e494d02e9',
      reason:
        '14 D-159 (owner, 2026-12-05): the pull request is squash-merged, so only its title lands on main, and the branch history is not rewritten.',
    }),
    Object.freeze({
      sha: '9f50116d6f2dd4c7074e5ba737729d2d238e1a6a',
      reason:
        '16 D-114 (owner, 2026-12-22): a comma in the scope; the pull request is squash-merged, so only its title lands on main, and the branch history is not rewritten.',
    }),
  ]),
);

const LOG_LINE = /^([0-9a-f]{40}|[0-9a-f]{64}) (.*)$/i;
const SHAPE = /^([^\s(!:]*)(?:\(([^)]*)\))?(!)?:(.*)$/;
const SCOPE = /^[a-z0-9./-]+$/;
const COMMIT_ID = /^[0-9a-f]{7,64}$/i;
const GIT_REVERT = /^Revert ".+"$/;
const MAX_LOG_BYTES = 16 * 1024 * 1024;

/**
 * @typedef {{ status: number | null, stdout?: string | null }} SpawnResult
 * @typedef {(command: string, args: readonly string[], options: { encoding: 'utf8', maxBuffer: number }) => SpawnResult} Spawner
 * @typedef {{ spawn?: Spawner, log?: (line: string) => void, error?: (line: string) => void }} Deps
 */

/**
 * @param {string} subject
 * @returns {{ ok: boolean, reason: string }}
 */
export function checkSubject(subject) {
  if (subject.trim() === '') {
    return { ok: false, reason: 'is empty' };
  }
  if (GIT_REVERT.test(subject)) {
    return { ok: true, reason: '' };
  }
  const shape = SHAPE.exec(subject);
  if (shape === null) {
    return { ok: false, reason: 'does not read type(scope): summary' };
  }
  const [, type = '', scope, , rest = ''] = shape;
  if (!CONVENTIONAL_TYPES.includes(type)) {
    const hint = CONVENTIONAL_TYPES.includes(type.toLowerCase()) ? ' (types are lower case)' : '';
    return { ok: false, reason: `type "${type}" is not one of ${CONVENTIONAL_TYPES.join(', ')}${hint}` };
  }
  if (scope !== undefined && !SCOPE.test(scope)) {
    return { ok: false, reason: 'scope must be lower case letters, digits, dots, slashes or dashes, and not empty' };
  }
  if (!/^ \S/.test(rest)) {
    return { ok: false, reason: 'needs one space and then a summary after the colon' };
  }
  return { ok: true, reason: '' };
}

/**
 * @param {Readonly<Record<string, string | undefined>>} [env]
 * @param {Deps} [deps]
 * @returns {number}
 */
export function main(env = process.env, deps = {}) {
  /** @type {Spawner} */
  const spawn = deps.spawn ?? ((command, args, options) => spawnSync(command, args, options));
  const log = deps.log ?? ((line) => process.stdout.write(`${line}\n`));
  const error = deps.error ?? ((line) => process.stderr.write(`${line}\n`));

  const base = env.BASE_SHA?.trim() ?? '';
  const head = env.HEAD_SHA?.trim() ?? '';
  for (const { name, value } of [
    { name: 'BASE_SHA', value: base },
    { name: 'HEAD_SHA', value: head },
  ]) {
    if (!COMMIT_ID.test(value)) {
      error(`commit-lint: ${name} is missing or not a commit id, so no commit could be checked.`);
      return 2;
    }
  }

  /** @type {SpawnResult} */
  let result;
  try {
    result = spawn('git', ['log', '--no-merges', '--format=%H %s', `${base}..${head}`], {
      encoding: 'utf8',
      maxBuffer: MAX_LOG_BYTES,
    });
  } catch {
    error('commit-lint: git log could not run, so no commit could be checked.');
    return 2;
  }
  if (result.status !== 0) {
    error('commit-lint: git log failed, so no commit could be checked.');
    return 2;
  }
  const lines = (result.stdout ?? '').split('\n').filter((line) => line.trim() !== '');

  /** @type {{ label: string, subject: string }[]} */
  const checked = [{ label: 'PR title', subject: env.PR_TITLE ?? '' }];
  let skipped = 0;
  for (const line of lines) {
    const parts = LOG_LINE.exec(line);
    // A line without a leading commit id keeps its whole text as the subject, so it is always checked.
    const id = parts?.[1]?.toLowerCase();
    const subject = parts?.[2] ?? line;
    const listed = id === undefined ? undefined : LISTED_COMMITS.find((entry) => entry.sha === id);
    if (listed !== undefined && id !== undefined) {
      skipped += 1;
      log(`commit-lint: skipped listed commit ${id.slice(0, 8)} "${subject}": ${listed.reason}`);
      continue;
    }
    checked.push({ label: id === undefined ? 'commit' : `commit ${id.slice(0, 8)}`, subject });
  }
  const offenders = checked
    .map((entry) => ({ ...entry, verdict: checkSubject(entry.subject) }))
    .filter((entry) => !entry.verdict.ok);
  for (const { label, subject, verdict } of offenders) {
    error(`commit-lint: ${label} "${subject}" ${verdict.reason}.`);
  }
  if (offenders.length > 0) {
    error(
      'Use "type(scope): summary", for example "feat(03): add the deploy gate". The PR title becomes the commit on main.',
    );
    return 1;
  }
  const note = skipped > 0 ? `, ${String(skipped)} listed commit${skipped === 1 ? '' : 's'} skipped` : '';
  log(
    `commit-lint: the PR title and ${String(checked.length - 1)} commit subjects follow Conventional Commits${note}.`,
  );
  return 0;
}

const invokedPath = process.argv[1];
if (invokedPath !== undefined && path.resolve(invokedPath) === fileURLToPath(import.meta.url)) {
  process.exitCode = main();
}
