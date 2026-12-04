// @ts-check
// `npm run lighthouse` (PERF-02, research Pattern 13; four pages since plan 11-36): scores the production public pages on
// the real host.
//   1. Takes the exclusive run lock web/.locks/e2e.lock, shared with `npm run e2e`, because both start the host on 5199.
//      It never shares a server with a Playwright run.
//   2. Waits while the shared machine is busy (shared-machine.mjs reads the shared preflight report), up to 15
//      minutes, then exits 1 (TOOL-WR-08). It never stops another process (CLAUDE.md shared machine).
//   3. Refuses to start when port 5199 is in use.
//   4. On a local run, resets and seeds CSPS_E2E with the guarded dev-seed tool, the same target as `npm run e2e`
//      (14 D-54), and refuses any other database. Only in CI (CI=true) does a set ConnectionStrings__Csps skip this step,
//      because CI seeds its own database; a local terminal value is ignored.
//   5. Builds production into src/Csps.Server/wwwroot (`vite build`; the budget gate runs inside it, plan 02-33).
//   6. Starts the real ASP.NET Core host on https://localhost:5199 serving that wwwroot, with ASPNETCORE_ENVIRONMENT (and,
//      on a local run, ConnectionStrings__Csps for CSPS_E2E) set on that one child only, and waits for /health.
//   7. Runs lighthouse 13.5.0 (owner-approved, D-25) on each of /, /products, /gallery and /contact with the default
//      mobile profile and error reporting off. Each JSON report goes to the git-ignored artifacts/lighthouse/ folder
//      (report.json for /, report-<page>.json for the others) and is never uploaded.
//   8. Stops the host it started (that child and its own children, nothing else) and checks every report with
//      assertReport (scripts/lighthouse-assert.mjs): every category >= 0.95, LCP < 2000 ms, CLS < 0.05, TBT < 200 ms. LCP
//      and the Performance score are report-only (D-29, 14 D-133): they print for every page but a miss does not fail the run;
//      any other miss on any page does.
// Node tools run on this Node binary with their JS entry, because Windows cannot spawn .cmd shims without a shell (L-22).
// Lighthouse drives the Chromium build of the pinned Playwright version when it is installed (CHROME_PATH on that child
// only), so the score does not move with the machine's own Chrome updates. Guide: docs/web/release-gates.md.
import { spawn, spawnSync } from 'node:child_process';
import { appendFileSync, existsSync, mkdirSync, readFileSync, rmSync } from 'node:fs';
import https from 'node:https';
import net from 'node:net';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { assertGateReport, layoutShiftCulprits, lcpMilliseconds, THRESHOLDS } from './lighthouse-assert.mjs';
import {
  acquireLock,
  E2E_PORT,
  e2eConnection,
  LOCALDB_E2E_CONNECTION,
  LOCK_PATH,
  lockTimeoutMessage,
  PORT_BUSY_MESSAGE,
  REPO_ROOT,
  WEB_DIRECTORY,
} from './e2e.mjs';
import { waitForSharedMachine } from './shared-machine.mjs';

export const SERVER_PROJECT = fileURLToPath(new URL('../../src/Csps.Server', import.meta.url));
export const WWWROOT = fileURLToPath(new URL('../../src/Csps.Server/wwwroot', import.meta.url));
export const ORIGIN = `https://localhost:${String(E2E_PORT)}`;
export const HEALTH_URL = `${ORIGIN}/health`;
/**
 * The exit status of one Lighthouse run. Lighthouse saves the report first and closes Chrome after; on Windows,
 * chrome-launcher can then fail to delete Chrome's temp profile (EPERM) and exit 1 with a complete report on disk. That
 * saved report is the real result, so a failing exit with a finished report (audits scored, no runtime error) counts as 0.
 * A missing report, or one with a runtime error such as NO_NAVSTART, keeps the failing status.
 * @param {number} status the exit status of the Lighthouse process.
 * @param {unknown} report the parsed report file, or null when there is none.
 * @returns {number}
 */
export function lighthouseExitStatus(status, report) {
  if (status === 0) {
    return 0;
  }
  const root = typeof report === 'object' && report !== null ? /** @type {Record<string, unknown>} */ (report) : {};
  const audits = typeof root.audits === 'object' && root.audits !== null ? Object.keys(root.audits) : [];
  return audits.length > 0 && root.runtimeError === undefined ? 0 : status;
}

/**
 * The pause before every page after the first. Lighthouse reports NO_NAVSTART ("run Lighthouse again") when a second Chrome
 * starts within a few seconds of the first one closing; a 15 second pause works, 4 seconds never did.
 */
export const PAGE_PAUSE_MS = 15_000;
/** How many more times a page that failed is run again (Lighthouse's own advice for NO_NAVSTART is "run it again"). */
export const PAGE_RETRIES = 2;
export const LIGHTHOUSE_URL = `${ORIGIN}/`;
/** The real public pages that are scored, Home first (D-28). */
export const LIGHTHOUSE_PAGES = Object.freeze(['/', '/products', '/gallery', '/contact']);
export const LIGHTHOUSE_URLS = Object.freeze(LIGHTHOUSE_PAGES.map((page) => `${ORIGIN}${page}`));
/** The Home report; the other pages write report-<page>.json next to it. */
export const REPORT_PATH = fileURLToPath(new URL('../../artifacts/lighthouse/report.json', import.meta.url));
/**
 * Where the JSON report of one page is written.
 * @param {string} page one of LIGHTHOUSE_PAGES, such as '/products'.
 * @returns {string}
 */
export function reportPathFor(page) {
  return page === '/' ? REPORT_PATH : path.join(path.dirname(REPORT_PATH), `report-${page.replace(/^\//, '')}.json`);
}
export const HEALTH_TIMEOUT_MS = 120_000;

const HEALTH_POLL_MS = 1000;

/**
 * @typedef {{ readonly kind: 'run', readonly name: 'seed' | 'build' | 'lighthouse', readonly page?: string, readonly command: string, readonly args: readonly string[], readonly cwd: string, readonly env?: Readonly<Record<string, string>> }} RunStep
 * @typedef {{ readonly kind: 'host', readonly name: 'host', readonly command: string, readonly args: readonly string[], readonly cwd: string, readonly env: Readonly<Record<string, string>>, readonly healthUrl: string }} HostStep
 * @typedef {{ readonly kind: 'assert', readonly name: 'assert', readonly page: string, readonly reportPath: string }} AssertStep
 * @typedef {{ readonly kind: 'refuse', readonly name: 'port-busy' | 'wrong-database', readonly message: string, readonly exitCode: 1 }} RefuseStep
 * @typedef {RunStep | HostStep | AssertStep | RefuseStep} Step
 * @typedef {{ stop(): Promise<void> }} RunningHost
 * @typedef {{ run(step: RunStep): number, startHost(step: HostStep): Promise<RunningHost>, readReport(file: string): unknown, log(line: string): void, summary?(text: string): void, sleep?(ms: number): Promise<void> }} Deps
 */

/**
 * The Lighthouse command line for one page: the mobile profile, JSON output, headless Chrome. Shared by this run and the
 * live audit (scripts/lighthouse-live.mjs), so both score a page the same way.
 * @param {string} url the page address.
 * @param {string} reportPath where the JSON report is written.
 * @param {{ ignoreCertificateErrors: boolean, noSandbox: boolean }} flags
 * @returns {string[]}
 */
export function lighthouseArgs(url, reportPath, { ignoreCertificateErrors, noSandbox }) {
  return [
    'node_modules/lighthouse/cli/index.js',
    url,
    '--output=json',
    `--output-path=${reportPath}`,
    '--quiet',
    // Lighthouse never sends crash reports anywhere (T-02-75).
    '--no-enable-error-reporting',
    '--form-factor=mobile',
    `--chrome-flags=--headless=new${ignoreCertificateErrors ? ' --ignore-certificate-errors' : ''}${noSandbox ? ' --no-sandbox' : ''}`,
  ];
}

/** Printed when a local run would seed or score any database but CSPS_E2E. It never names the connection (CWE-532). */
export const WRONG_DATABASE_MESSAGE =
  'a local run scores only CSPS_E2E. CSPS_E2E_CONNECTION names another database or none, so nothing ran. Unset it or point it at CSPS_E2E.';

/**
 * The database a connection string names in its Database or Initial Catalog key, or '' when it names none.
 * @param {string} connection
 * @returns {string}
 */
export function databaseOf(connection) {
  for (const part of connection.split(';')) {
    const [key = '', ...value] = part.split('=');
    const name = key.trim().toLowerCase();
    if (name === 'database' || name === 'initial catalog') {
      return value.join('=').trim();
    }
  }
  return '';
}

/**
 * The run as data, so the order and the exact commands are unit-tested without starting anything.
 * @param {{ portBusy: boolean, chromePath?: string, noSandbox?: boolean, env?: Readonly<Record<string, string | undefined>> }} options
 * @returns {readonly Step[]}
 */
export function planSteps({ portBusy, chromePath, noSandbox = false, env = process.env }) {
  if (portBusy) {
    return [{ kind: 'refuse', name: 'port-busy', message: PORT_BUSY_MESSAGE, exitCode: 1 }];
  }
  /** @type {Step[]} */
  const steps = [];
  // Only CI may hand the host its own database; a value left in a local terminal is ignored (review WR-05).
  const inherited = env.CI === 'true' && (env.ConnectionStrings__Csps?.trim() ?? '') !== '';
  /** @type {Record<string, string>} */
  const hostDatabase = {};
  if (!inherited) {
    // A local run scores seeded CSPS_E2E, never a dev database with real photos (14 D-54). DevSeedTargetGuard refuses
    // anything but CSPS_Dev/CSPS_E2E on LocalDB or a loopback container; executeSteps never prints the connection.
    const connection = e2eConnection(env);
    if (databaseOf(connection).toUpperCase() !== 'CSPS_E2E') {
      return [{ kind: 'refuse', name: 'wrong-database', message: WRONG_DATABASE_MESSAGE, exitCode: 1 }];
    }
    const seedTarget =
      connection === LOCALDB_E2E_CONNECTION ? ['--database', 'CSPS_E2E'] : ['--connection', connection];
    steps.push({
      kind: 'run',
      name: 'seed',
      command: 'dotnet',
      args: ['run', '--project', 'tools/Csps.DevSeed', '--', '--reset', ...seedTarget],
      cwd: REPO_ROOT,
    });
    hostDatabase.ConnectionStrings__Csps = connection;
  }
  steps.push(
    {
      kind: 'run',
      name: 'build',
      command: process.execPath,
      args: ['node_modules/vite/bin/vite.js', 'build'],
      cwd: WEB_DIRECTORY,
    },
    {
      kind: 'host',
      name: 'host',
      command: 'dotnet',
      args: ['run', '--project', SERVER_PROJECT, '--no-launch-profile', '--', '--urls', ORIGIN, '--webroot', WWWROOT],
      cwd: SERVER_PROJECT,
      // Development reads the JWT key and the Data Protection certificate from user-secrets; set on this child only.
      env: { ASPNETCORE_ENVIRONMENT: 'Development', ...hostDatabase },
      healthUrl: HEALTH_URL,
    },
  );
  for (const page of LIGHTHOUSE_PAGES) {
    steps.push({
      kind: 'run',
      name: 'lighthouse',
      page,
      command: process.execPath,
      // The local host uses the ASP.NET Core development certificate, so the certificate check is off.
      args: lighthouseArgs(`${ORIGIN}${page}`, reportPathFor(page), { ignoreCertificateErrors: true, noSandbox }),
      cwd: WEB_DIRECTORY,
      env: chromePath === undefined ? {} : { CHROME_PATH: chromePath },
    });
  }
  for (const page of LIGHTHOUSE_PAGES) {
    steps.push({ kind: 'assert', name: 'assert', page, reportPath: reportPathFor(page) });
  }
  return steps;
}

/**
 * The one-line LCP table printed after the last page: the target is the limit in THRESHOLDS, kept report-only by D-29.
 * @param {readonly { page: string, lcp: number | null }[]} rows
 * @returns {string}
 */
function lcpTable(rows) {
  const target = THRESHOLDS.metrics.find((metric) => metric.id === 'largest-contentful-paint')?.below;
  const cells = rows.map(({ page, lcp }) => `${page} ${lcp === null ? 'no value' : `${String(lcp)} ms`}`);
  return `LCP by page (target ${String(target)} ms, report only, D-29): ${cells.join(', ')}`;
}

/**
 * Runs the steps in order. The host is stopped as soon as lighthouse has finished the last page, whether it passed or not,
 * and on any failure after it started. Every page's report is checked and printed even when an earlier page missed.
 * @param {readonly Step[]} steps
 * @param {Deps} deps
 * @returns {Promise<number>} 0 when every report passed; otherwise the failing step's exit code (1 for a refusal, a host
 *   that never became healthy, or a report that misses a threshold).
 */
export async function executeSteps(steps, deps) {
  /** @type {RunningHost | null} */
  let host = null;
  const stopHost = async () => {
    if (host !== null) {
      const running = host;
      host = null;
      await running.stop();
    }
  };
  /** @type {{ page: string, lcp: number | null }[]} */
  const lcpByPage = [];
  let failed = false;
  try {
    for (const [index, step] of steps.entries()) {
      const next = steps[index + 1];
      switch (step.kind) {
        case 'refuse':
          deps.log(`lighthouse: ${step.message}`);
          return step.exitCode;
        case 'host':
          try {
            host = await deps.startHost(step);
          } catch (error) {
            deps.log(`lighthouse: ${error instanceof Error ? error.message : String(error)}`);
            return 1;
          }
          break;
        case 'run': {
          if (step.name === 'lighthouse' && steps[index - 1]?.name === 'lighthouse') {
            await deps.sleep?.(PAGE_PAUSE_MS);
          }
          let status = deps.run(step);
          // Lighthouse answers NO_NAVSTART on some runs and says to run it again: a page gets PAGE_RETRIES more tries.
          for (let attempt = 1; step.name === 'lighthouse' && status !== 0 && attempt <= PAGE_RETRIES; attempt += 1) {
            deps.log(
              `lighthouse ${step.page ?? ''}: run ${String(attempt)} of ${String(PAGE_RETRIES + 1)} failed with exit code ${String(status)}, running it again.`,
            );
            await deps.sleep?.(PAGE_PAUSE_MS);
            status = deps.run(step);
          }
          // One host serves every page: it stops after the last page, or at once when a page failed.
          if (step.name === 'lighthouse' && (status !== 0 || next?.name !== 'lighthouse')) {
            await stopHost();
          }
          if (status !== 0) {
            deps.log(
              `lighthouse: ${step.name}${step.page === undefined ? '' : ` ${step.page}`} failed with exit code ${String(status)}.`,
            );
            return status;
          }
          break;
        }
        case 'assert': {
          const prefix = `lighthouse ${step.page}:`;
          const report = deps.readReport(step.reportPath);
          const result = assertGateReport(report);
          for (const line of result.lines) {
            deps.log(`${prefix} ${line}`);
          }
          for (const failure of result.failures) {
            deps.log(`${prefix} ${failure}`);
          }
          for (const warning of result.warnings) {
            deps.log(`${prefix} WAIVED ${warning}`);
          }
          // The run page shows the scores and the waived LCP value against its target on every run.
          deps.summary?.(`### Lighthouse ${step.page}\n\n${result.lines.map((line) => `- ${line}`).join('\n')}\n`);
          if (!result.passed) {
            failed = true;
            for (const line of layoutShiftCulprits(report)) {
              deps.log(`${prefix} ${line}`);
            }
          }
          deps.log(
            result.passed
              ? `${prefix} passed (report: ${step.reportPath})`
              : `${prefix} ${String(result.failures.length)} threshold(s) missed (report: ${step.reportPath})`,
          );
          lcpByPage.push({ page: step.page, lcp: lcpMilliseconds(report) });
          if (next?.name !== 'assert') {
            deps.log(`lighthouse: ${lcpTable(lcpByPage)}`);
            return failed ? 1 : 0;
          }
          break;
        }
      }
    }
    return failed ? 1 : 0;
  } finally {
    await stopHost();
  }
}

/**
 * True when GET url answers 200. The host uses the development certificate, so this one localhost probe skips the
 * certificate check.
 * @param {string} url
 * @returns {Promise<boolean>}
 */
function answersOk(url) {
  return new Promise((resolve) => {
    const request = https.get(url, { rejectUnauthorized: false, timeout: 2000 }, (response) => {
      response.resume();
      resolve(response.statusCode === 200);
    });
    request.once('timeout', () => {
      request.destroy();
      resolve(false);
    });
    request.once('error', () => {
      resolve(false);
    });
  });
}

/**
 * The pids of the hosts this process started that have not exited yet (TOOL-WR-10).
 * @type {Set<number>}
 */
const runningHosts = new Set();

/**
 * Stops one host this process started, synchronously, so a signal handler can call it before process.exit. On Windows
 * it ends that child's own tree by its pid (taskkill /T /F); on Linux and macOS, where the host runs in its own process
 * group (the terminal's Ctrl+C never reaches it), it sends SIGTERM to that group and SIGKILL after the grace period.
 * Nothing else is ever signalled.
 * @param {number} pid the host child's pid
 * @param {{ platform?: string, kill?: (pid: number, signal: string) => void, taskkill?: (pid: number) => void,
 *   isGone?: (pid: number) => boolean, sleepSync?: (ms: number) => void, graceMs?: number }} [tools]
 */
export function stopHostSync(pid, tools = {}) {
  const {
    platform = process.platform,
    kill = (target, signal) => {
      process.kill(target, signal);
    },
    taskkill = (target) => {
      spawnSync('taskkill', ['/pid', String(target), '/T', '/F'], { stdio: 'ignore' });
    },
    isGone = (target) => {
      try {
        process.kill(target, 0);
        return false;
      } catch {
        return true;
      }
    },
    sleepSync = (ms) => {
      Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);
    },
    graceMs = 3000,
  } = tools;
  if (platform === 'win32') {
    taskkill(pid);
    return;
  }
  try {
    kill(-pid, 'SIGTERM');
  } catch {
    return;
  }
  for (let waited = 0; waited < graceMs; waited += 100) {
    if (isGone(-pid)) {
      return;
    }
    sleepSync(100);
  }
  if (!isGone(-pid)) {
    try {
      kill(-pid, 'SIGKILL');
    } catch {
      // Gone between the check and the signal.
    }
  }
}

/** Stops every host this process started and has not seen exit; for signal handlers (TOOL-WR-10). */
export function stopRunningHostsSync() {
  for (const pid of runningHosts) {
    stopHostSync(pid);
  }
  runningHosts.clear();
}

/**
 * Starts the host and waits for /health. Rejects when the host exits first (for example because something else took the
 * port) or when /health does not answer within two minutes; in both cases the child is stopped first. Shared with
 * the owner review run (scripts/owner-review.mjs, plan 02-36).
 * @param {HostStep} step
 * @returns {Promise<RunningHost>}
 */
export async function startHost(step) {
  const child = spawn(step.command, [...step.args], {
    cwd: step.cwd,
    env: { ...process.env, ...step.env },
    stdio: 'inherit',
    // Its own process group on Linux and macOS, so stopping it reaches `dotnet run`'s app process too.
    detached: process.platform !== 'win32',
  });
  /** @type {{ exited: boolean, code: number | null }} */
  const state = { exited: false, code: null };
  const pid = child.pid;
  if (pid !== undefined) {
    runningHosts.add(pid);
  }
  const exitPromise = new Promise((resolve) => {
    child.once('exit', (code) => {
      state.exited = true;
      state.code = code;
      if (pid !== undefined) {
        runningHosts.delete(pid);
      }
      resolve(undefined);
    });
  });
  const stop = async () => {
    if (state.exited || child.pid === undefined) {
      return;
    }
    if (process.platform === 'win32') {
      // The tree of this one child (`dotnet run` and the app it started), by its own PID; nothing else.
      spawnSync('taskkill', ['/pid', String(child.pid), '/T', '/F'], { stdio: 'ignore' });
    } else {
      process.kill(-child.pid, 'SIGTERM');
    }
    await exitPromise;
  };

  const deadline = Date.now() + HEALTH_TIMEOUT_MS;
  for (;;) {
    if (state.exited) {
      throw new Error(`the host exited with code ${String(state.code)} before ${step.healthUrl} answered.`);
    }
    if (await answersOk(step.healthUrl)) {
      return { stop };
    }
    if (Date.now() > deadline) {
      await stop();
      throw new Error(`the host did not answer ${step.healthUrl} within ${String(HEALTH_TIMEOUT_MS / 1000)} s.`);
    }
    await new Promise((resolve) => {
      setTimeout(resolve, HEALTH_POLL_MS);
    });
  }
}

/**
 * @param {string} file
 * @returns {unknown} the parsed report, or null when the file is missing or not JSON.
 */
function readSavedReport(file) {
  try {
    return existsSync(file) ? /** @type {unknown} */ (JSON.parse(readFileSync(file, 'utf8'))) : null;
  } catch {
    return null;
  }
}

/**
 * @typedef {{ spawn(command: string, args: readonly string[], options: { cwd: string, env: NodeJS.ProcessEnv, stdio: 'inherit' }): { status: number | null }, readSaved(file: string): unknown, prepare(file: string): void, write(text: string): void }} ProcessIo
 */

/** @type {ProcessIo} */
const processIo = {
  spawn: (command, args, options) => spawnSync(command, [...args], options),
  readSaved: readSavedReport,
  prepare: (file) => {
    // A report left by an earlier run must never be read as this run's result.
    mkdirSync(path.dirname(file), { recursive: true });
    rmSync(file, { force: true });
  },
  write: (text) => {
    process.stdout.write(text);
  },
};

/**
 * Runs one Lighthouse command and returns its exit status, counting a failing exit with a finished report as a pass (see
 * lighthouseExitStatus).
 * @param {{ command: string, args: readonly string[], cwd: string, env?: Readonly<Record<string, string>> }} step
 * @param {string} reportPath where the command writes its report.
 * @param {string} label the page, for the printed note.
 * @param {ProcessIo} io
 * @returns {number}
 */
function runLighthouseProcess(step, reportPath, label, io) {
  io.prepare(reportPath);
  const result = io.spawn(step.command, step.args, {
    cwd: step.cwd,
    env: { ...process.env, ...step.env },
    stdio: 'inherit',
  });
  const status = result.status ?? 1;
  if (status === 0) {
    return 0;
  }
  const effective = lighthouseExitStatus(status, io.readSaved(reportPath));
  if (effective === 0) {
    io.write(
      `lighthouse ${label}: exit ${String(status)} after the report was saved (Chrome's temp folder could not be deleted); the saved report is used.\n`,
    );
  }
  return effective;
}

/**
 * Runs Lighthouse on one page of any address and writes its JSON report. It starts no host, so it can score a site that is
 * already running. The certificate check stays on: the live site has a real certificate.
 * @param {string} url the page address.
 * @param {string} reportPath where the JSON report is written.
 * @param {{ chromePath?: string, noSandbox?: boolean, io?: ProcessIo }} [options]
 * @returns {number} 0 when the report was written, otherwise the failing exit status.
 */
export function runLighthousePage(url, reportPath, options = {}) {
  const { chromePath, noSandbox = false, io = processIo } = options;
  return runLighthouseProcess(
    {
      command: process.execPath,
      args: lighthouseArgs(url, reportPath, { ignoreCertificateErrors: false, noSandbox }),
      cwd: WEB_DIRECTORY,
      env: chromePath === undefined ? {} : { CHROME_PATH: chromePath },
    },
    reportPath,
    new URL(url).pathname,
    io,
  );
}

/**
 * @param {RunStep} step
 * @returns {number}
 */
function runStep(step) {
  if (step.name === 'lighthouse') {
    return runLighthouseProcess(step, reportPathFor(step.page ?? '/'), step.page ?? '/', processIo);
  }
  const result = spawnSync(step.command, [...step.args], {
    cwd: step.cwd,
    env: { ...process.env, ...step.env },
    stdio: 'inherit',
  });
  return result.status ?? 1;
}

/**
 * True when something accepts a TCP connection on port 5199 at this address.
 * @param {string} host
 * @returns {Promise<boolean>}
 */
function somethingAnswers(host) {
  return new Promise((resolve) => {
    const socket = net.connect({ port: E2E_PORT, host });
    socket.setTimeout(1000);
    socket.once('connect', () => {
      socket.destroy();
      resolve(true);
    });
    socket.once('timeout', () => {
      socket.destroy();
      resolve(false);
    });
    socket.once('error', () => {
      resolve(false);
    });
  });
}

/** @returns {Promise<boolean>} true when port 5199 answers on the IPv4 or the IPv6 loopback. */
export async function portIsBusy() {
  for (const host of ['127.0.0.1', '::1']) {
    if (await somethingAnswers(host)) {
      return true;
    }
  }
  return false;
}

/** @returns {Promise<string | undefined>} the pinned Playwright Chromium, when it is installed. */
export async function playwrightChromium() {
  try {
    const { chromium } = await import('@playwright/test');
    const executable = chromium.executablePath();
    return existsSync(executable) ? executable : undefined;
  } catch {
    return undefined;
  }
}

/** @returns {Promise<number>} */
async function main() {
  const release = await acquireLock(LOCK_PATH);
  if (release === null) {
    process.stderr.write(`lighthouse: ${lockTimeoutMessage(LOCK_PATH)}\n`);
    return 1;
  }
  const onSignal = () => {
    // TOOL-WR-10: process.exit skips every finally, so the host this run started is stopped here first.
    stopRunningHostsSync();
    release();
    process.exit(130);
  };
  process.once('SIGINT', onSignal);
  process.once('SIGTERM', onSignal);
  process.once('SIGHUP', onSignal);
  process.once('exit', release);
  try {
    // TOOL-WR-08: wait while another project uses this machine (shared-machine.mjs); never stop anything.
    const busy = await waitForSharedMachine({ label: 'lighthouse' });
    if (busy !== null) {
      process.stderr.write(`${busy}\n`);
      return 1;
    }
    const chromePath = await playwrightChromium();
    const steps = planSteps({
      portBusy: await portIsBusy(),
      ...(chromePath === undefined ? {} : { chromePath }),
      // The ubuntu CI runner blocks Chrome's sandbox; a developer machine keeps it.
      noSandbox: process.platform === 'linux' && process.env.CI === 'true',
    });
    return await executeSteps(steps, {
      run: runStep,
      startHost,
      readReport: (file) => (existsSync(file) ? /** @type {unknown} */ (JSON.parse(readFileSync(file, 'utf8'))) : null),
      log: (line) => {
        process.stdout.write(`${line}\n`);
      },
      sleep: (ms) =>
        new Promise((resolve) => {
          setTimeout(resolve, ms);
        }),
      summary: (text) => {
        const file = process.env.GITHUB_STEP_SUMMARY;
        if (file !== undefined && file !== '') {
          appendFileSync(file, text);
        }
      },
    });
  } finally {
    release();
  }
}

const invokedPath = process.argv[1];
if (invokedPath !== undefined && path.resolve(invokedPath) === fileURLToPath(import.meta.url)) {
  process.exitCode = await main();
}
