// @ts-check
// `node web/scripts/zap-triage.mjs <report.json> <rules.tsv> <target> <minUrls> <urlCount | zap.log>` (SEC-05, 14 D-03): the
// last step of the CI ZAP scan (.github/workflows/zap.yml). It compares ZAP's traditional JSON report with .github/zap/rules.tsv
// and exits 1 unless every alert has an outcome:
//   - a High or Medium alert passes only with an `accepted` row whose reason names an owner ruling ("14 D-nn");
//   - a Low or Info alert passes with any valid row (fixed, accepted or false-alarm);
//   - a missing, unreadable or empty report, a report with no site entry for the target, or a spider that found fewer URLs than
//     expected fails, so a skipped or empty scan is never counted as clean.
// The output lists alerts by risk (High first), then rule id, so the same alerts always print the same text. Node built-ins
// only. The run log is public, so only rule ids, ZAP rule names and the owner's reasons from rules.tsv are printed.
import { readFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

/**
 * @typedef {'fixed' | 'accepted' | 'false-alarm'} Outcome
 * @typedef {{ readonly outcome: Outcome, readonly reason: string }} Rule
 * @typedef {{ readonly target: string, readonly minUrls: number, readonly urlCount?: number | null | undefined }} Options
 * @typedef {{ readonly ok: boolean, readonly lines: readonly string[] }} Result
 * @typedef {{ id: string, risk: number, name: string }} Finding
 */

/** The outcomes a rules row may have (14 D-03). */
export const OUTCOMES = Object.freeze(['fixed', 'accepted', 'false-alarm']);

/** The first row of rules.tsv. */
export const HEADER = 'ruleId\toutcome\treason';

const RULING = /14 D-\d+/;
const RULE_ID = /^[0-9]+$/;
const RISK_LABELS = Object.freeze(['Info', 'Low', 'Medium', 'High']);
const HIGH_RISK = 3;
const MEDIUM_RISK = 2;
const NAME_LIMIT = 80;
const SPACE_CODE = 0x20;
const DELETE_CODE = 0x7f;
const USAGE =
  'Usage: node web/scripts/zap-triage.mjs <report.json> <rules.tsv> <target> <minUrls> <urlCount | zap.log>';

/**
 * Reads rules.tsv: a header row, then one `ruleId<TAB>outcome<TAB>reason` row per rule. Blank lines and lines that start with # are
 * skipped. A duplicate rule id, an unknown outcome, an empty reason or a wrong header throws, so a broken file fails the job.
 * @param {string} text
 * @returns {Map<string, Rule>}
 */
export function parseRules(text) {
  const rows = text
    .split(/\r?\n/)
    .map((line, index) => ({ line, number: index + 1 }))
    .filter(({ line }) => line.trim() !== '' && !line.startsWith('#'));

  const first = rows[0];
  if (first?.line.trim() !== HEADER) {
    throw new Error('The rules file must start with the header row "ruleId<TAB>outcome<TAB>reason".');
  }

  /** @type {Map<string, Rule>} */
  const rules = new Map();
  for (const { line, number } of rows.slice(1)) {
    const columns = line.split('\t');
    if (columns.length !== 3) {
      throw new Error(`Rules line ${String(number)}: a row has 3 columns separated by tabs.`);
    }
    const id = (columns[0] ?? '').trim();
    const outcome = (columns[1] ?? '').trim();
    const reason = (columns[2] ?? '').trim();
    if (!RULE_ID.test(id)) {
      throw new Error(`Rules line ${String(number)}: the rule id "${id}" must be a number.`);
    }
    if (!isOutcome(outcome)) {
      throw new Error(`Rules line ${String(number)}: the outcome "${outcome}" must be fixed, accepted or false-alarm.`);
    }
    if (reason === '') {
      throw new Error(`Rules line ${String(number)}: rule ${id} needs a reason.`);
    }
    if (rules.has(id)) {
      throw new Error(`Rules line ${String(number)}: rule ${id} appears more than once.`);
    }
    rules.set(id, { outcome, reason });
  }
  return rules;
}

/**
 * @param {string} value
 * @returns {value is Outcome}
 */
function isOutcome(value) {
  return OUTCOMES.includes(value);
}

/**
 * The URL count from the spider job line of the ZAP log ("Job spider found 17 URLs"), or null when there is none.
 * @param {string} logText
 * @returns {number | null}
 */
export function spiderUrlCount(logText) {
  const match = /\bspider\b[^\n]*?\bfound\s+(\d+)\s+URLs?\b/i.exec(logText);
  return match?.[1] === undefined ? null : Number(match[1]);
}

/**
 * @param {unknown} value
 * @returns {Record<string, unknown> | null}
 */
function asRecord(value) {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
    ? /** @type {Record<string, unknown>} */ (value)
    : null;
}

/**
 * ZAP writes the risk code as a string ("2"). Anything that is not 0 to 3 counts as High, never as clean.
 * @param {unknown} value
 * @returns {number}
 */
function riskOf(value) {
  const number =
    typeof value === 'number'
      ? value
      : typeof value === 'string' && /^\d$/.test(value.trim())
        ? Number(value.trim())
        : Number.NaN;
  return Number.isInteger(number) && number >= 0 && number <= HIGH_RISK ? number : HIGH_RISK;
}

/**
 * One line of text: control characters become spaces and the length is capped, so a report cannot shape the log.
 * @param {unknown} value
 * @returns {string}
 */
function cleanName(value) {
  const text = typeof value === 'string' ? value : '';
  const spaced = Array.from(text, (character) => {
    const code = character.codePointAt(0) ?? 0;
    return code < SPACE_CODE || code === DELETE_CODE ? ' ' : character;
  });
  return spaced.join('').trim().slice(0, NAME_LIMIT);
}

/**
 * One finding per rule id across every site of the report: the highest risk, with the smallest name at that risk.
 * @param {readonly Record<string, unknown>[]} sites
 * @returns {Finding[]}
 */
function collectFindings(sites) {
  /** @type {Map<string, Finding>} */
  const byId = new Map();
  for (const site of sites) {
    const alerts = Array.isArray(site.alerts) ? /** @type {unknown[]} */ (site.alerts) : [];
    for (const raw of alerts) {
      const alert = asRecord(raw) ?? {};
      const rawId =
        typeof alert.pluginid === 'string' || typeof alert.pluginid === 'number' ? String(alert.pluginid).trim() : '';
      const id = rawId === '' ? 'unknown' : rawId;
      const risk = riskOf(alert.riskcode);
      const name = cleanName(alert.name ?? alert.alert);
      const seen = byId.get(id);
      if (seen === undefined || risk > seen.risk || (risk === seen.risk && name < seen.name)) {
        byId.set(id, { id, risk, name });
      }
    }
  }
  return [...byId.values()].sort(compareFindings);
}

/**
 * High first, then the rule id as a number (ids that are not numbers come last, in text order).
 * @param {Finding} a
 * @param {Finding} b
 * @returns {number}
 */
function compareFindings(a, b) {
  if (a.risk !== b.risk) {
    return b.risk - a.risk;
  }
  const aNumber = RULE_ID.test(a.id);
  const bNumber = RULE_ID.test(b.id);
  if (aNumber && bNumber) {
    return Number(a.id) - Number(b.id);
  }
  if (aNumber !== bNumber) {
    return aNumber ? -1 : 1;
  }
  return a.id < b.id ? -1 : a.id > b.id ? 1 : 0;
}

/**
 * The verdict for one finding: null when it passes, otherwise the reason it fails.
 * @param {Finding} finding
 * @param {Rule | undefined} rule
 * @returns {{ failure: string | null, detail: string }}
 */
function judge(finding, rule) {
  if (rule === undefined) {
    return {
      failure: 'no row for this rule in .github/zap/rules.tsv. Add one with an outcome and a reason, or fix the cause.',
      detail: '',
    };
  }
  const detail = `${rule.outcome}: ${rule.reason}`;
  if (finding.risk < MEDIUM_RISK) {
    return { failure: null, detail };
  }
  if (rule.outcome === 'accepted') {
    return RULING.test(rule.reason)
      ? { failure: null, detail }
      : {
          failure: 'accepted, but the reason names no owner ruling (14 D-nn). A High or Medium alert needs one.',
          detail,
        };
  }
  if (rule.outcome === 'fixed') {
    return { failure: 'the row says fixed, but the rule still fires.', detail };
  }
  return {
    failure: 'false-alarm is not enough for a High or Medium alert: fix it or get a named owner acceptance (14 D-nn).',
    detail,
  };
}

/**
 * Judges a ZAP traditional JSON report against the rules.
 * @param {unknown} report The parsed report, or anything else when it could not be read.
 * @param {ReadonlyMap<string, Rule>} rules
 * @param {Options} options
 * @returns {Result}
 */
export function triage(report, rules, options) {
  const { target, minUrls, urlCount } = options;
  const root = asRecord(report);
  const siteList = root !== null && Array.isArray(root.site) ? /** @type {unknown[]} */ (root.site) : [];
  const sites = siteList.map(asRecord).filter((site) => site !== null);

  if (sites.length === 0) {
    return refuse(
      'The ZAP report is missing, unreadable or has no site, so this scan does not count as clean.',
      target,
    );
  }
  if (!sites.some((site) => site['@name'] === target)) {
    return refuse(`The ZAP report has no site entry for ${target}, so this scan does not count as clean.`, target);
  }

  /** @type {string[]} */
  const problems = [];
  const known = typeof urlCount === 'number' && Number.isInteger(urlCount) && urlCount >= 0;
  if (!known) {
    problems.push('FAIL The spider URL count is missing or unreadable, so this scan does not count as clean.');
  } else if (urlCount < minUrls) {
    problems.push(
      `FAIL The spider found ${plural(urlCount, 'URL')}, fewer than the ${String(minUrls)} a clean scan needs.`,
    );
  }

  const findings = collectFindings(sites);
  const alertLines = findings.map((finding) => {
    const verdict = judge(finding, rules.get(finding.id));
    const label = RISK_LABELS[finding.risk] ?? 'High';
    const status = verdict.failure === null ? 'PASS' : 'FAIL';
    const text = verdict.failure ?? verdict.detail;
    return `${status} ${label} ${finding.id} ${finding.name}: ${text}`;
  });

  const failing = problems.length + alertLines.filter((line) => line.startsWith('FAIL')).length;
  const found = known ? `${plural(urlCount, 'URL')} found by the spider` : 'spider URL count unknown';
  const summary = `ZAP triage for ${target}: ${plural(findings.length, 'alert')}, ${String(failing)} failing, ${found}.`;
  return { ok: failing === 0, lines: [...problems, ...alertLines, summary] };
}

/**
 * @param {string} message
 * @param {string} target
 * @returns {Result}
 */
function refuse(message, target) {
  return { ok: false, lines: [`FAIL ${message}`, `ZAP triage for ${target}: no usable report, 1 failing.`] };
}

/**
 * @param {number} count
 * @param {string} noun
 * @returns {string}
 */
function plural(count, noun) {
  return `${String(count)} ${noun}${count === 1 ? '' : 's'}`;
}

/**
 * The parsed report, or null when it is missing or is not JSON (the triage then fails closed).
 * @param {string} reportPath
 * @param {(file: string) => string} readText
 * @returns {unknown}
 */
function readReport(reportPath, readText) {
  try {
    return JSON.parse(readText(reportPath));
  } catch {
    return null;
  }
}

/**
 * The spider URL count: a plain number, or the count read from the ZAP log file. Null when the log is unreadable or has none.
 * @param {string} countArg
 * @param {(file: string) => string} readText
 * @returns {number | null}
 */
function readUrlCount(countArg, readText) {
  if (/^\d+$/.test(countArg)) {
    return Number(countArg);
  }
  try {
    return spiderUrlCount(readText(countArg));
  } catch {
    return null;
  }
}

/**
 * The command line: reads the files, prints the triage lines and returns the exit code. The files and the output are passed in, so
 * the tests read nothing from disk.
 * @param {readonly string[]} args report path, rules path, target, minimum URLs, then a URL count or the path of the ZAP log
 * @param {(file: string) => string} readText
 * @param {(text: string) => void} write
 * @returns {number}
 */
export function runCli(args, readText, write) {
  const [reportPath, rulesPath, target, minUrlsText, countArg] = args;
  if (
    args.length !== 5 ||
    reportPath === undefined ||
    rulesPath === undefined ||
    target === undefined ||
    countArg === undefined ||
    !/^\d+$/.test(minUrlsText ?? '')
  ) {
    write(USAGE);
    return 1;
  }

  /** @type {Map<string, Rule>} */
  let rules;
  try {
    rules = parseRules(readText(rulesPath));
  } catch (error) {
    write(`The rules file could not be used: ${error instanceof Error ? error.message : 'unreadable.'}`);
    return 1;
  }

  const report = readReport(reportPath, readText);
  const urlCount = readUrlCount(countArg, readText);
  const result = triage(report, rules, { target, minUrls: Number(minUrlsText), urlCount });
  write(result.lines.join('\n'));
  return result.ok ? 0 : 1;
}

const invokedPath = process.argv[1];
if (invokedPath !== undefined && path.resolve(invokedPath) === fileURLToPath(import.meta.url)) {
  process.exitCode = runCli(
    process.argv.slice(2),
    (file) => readFileSync(file, 'utf8'),
    (text) => {
      process.stdout.write(`${text}\n`);
    },
  );
}
