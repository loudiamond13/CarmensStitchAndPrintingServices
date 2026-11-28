// @vitest-environment node
// Pins the CI ZAP triage (SEC-05, 14 D-03). triage() compares a ZAP traditional JSON report with .github/zap/rules.tsv:
// a High or Medium alert passes only with an `accepted` row that names an owner ruling ("14 D-nn"), a Low or Info alert
// needs any valid row, and a missing, empty or off-target report or a spider that found too few URLs fails, so a skipped
// or empty scan is never counted as clean. parseRules() rejects a duplicate rule id, an unknown outcome and an empty
// reason. The output is sorted by risk (High first) then rule id, so the same alerts always print the same text.
import { describe, expect, it } from 'vitest';
import { parseRules, runCli, spiderUrlCount, triage } from './zap-triage.mjs';

const TARGET = 'https://localhost:7028';
const HEADER = 'ruleId\toutcome\treason';

interface AlertInput {
  readonly pluginid: string;
  readonly riskcode: number | string;
  readonly name?: string;
}

function alertOf({ pluginid, riskcode, name }: AlertInput): Record<string, unknown> {
  return { pluginid, alertRef: `${pluginid}-1`, name: name ?? `Rule ${pluginid}`, riskcode, instances: [] };
}

function reportOf(alerts: readonly AlertInput[], siteName: string = TARGET): Record<string, unknown> {
  return { '@programName': 'ZAP', site: [{ '@name': siteName, alerts: alerts.map(alertOf) }] };
}

function rulesOf(...rows: readonly string[]): ReturnType<typeof parseRules> {
  return parseRules([HEADER, ...rows].join('\n'));
}

const OPTIONS = { target: TARGET, minUrls: 5, urlCount: 12 };

describe('triage: High and Medium alerts (14 D-03)', () => {
  it('fails a High alert that has no rules row', () => {
    const result = triage(reportOf([{ pluginid: '40012', riskcode: 3 }]), rulesOf(), OPTIONS);
    expect(result.ok).toBe(false);
    expect(result.lines.join('\n')).toContain('FAIL High 40012');
  });

  it('fails a Medium alert that has no rules row', () => {
    const result = triage(reportOf([{ pluginid: '10038', riskcode: 2 }]), rulesOf(), OPTIONS);
    expect(result.ok).toBe(false);
    expect(result.lines.join('\n')).toContain('FAIL Medium 10038');
  });

  it('passes a High or Medium alert that is accepted with a named owner ruling', () => {
    const rules = rulesOf(
      '40012\taccepted\tOwner ruling 14 D-120: the shell page is public on purpose.',
      '10038\taccepted\t14 D-121 accepts it.',
    );
    const result = triage(
      reportOf([
        { pluginid: '40012', riskcode: 3 },
        { pluginid: '10038', riskcode: 2 },
      ]),
      rules,
      OPTIONS,
    );
    expect(result.ok).toBe(true);
    expect(result.lines.join('\n')).not.toContain('FAIL');
  });

  it('fails an accepted High or Medium alert whose reason names no 14 D- ruling', () => {
    const result = triage(
      reportOf([{ pluginid: '10038', riskcode: 2 }]),
      rulesOf('10038\taccepted\tLooks harmless to me.'),
      OPTIONS,
    );
    expect(result.ok).toBe(false);
    expect(result.lines.join('\n')).toContain('14 D-');
  });

  it('fails a Medium alert whose row says fixed, because a fixed rule must not fire any more', () => {
    const result = triage(
      reportOf([{ pluginid: '10038', riskcode: 2 }]),
      rulesOf('10038\tfixed\tHeader added in plan 14-03.'),
      OPTIONS,
    );
    expect(result.ok).toBe(false);
    expect(result.lines.join('\n')).toContain('still fires');
  });

  it('fails a High or Medium alert marked false-alarm, because only a fix or a named acceptance counts', () => {
    const result = triage(
      reportOf([{ pluginid: '10038', riskcode: 2 }]),
      rulesOf('10038\tfalse-alarm\tThe scanner is wrong.'),
      OPTIONS,
    );
    expect(result.ok).toBe(false);
  });

  it('does not fail a fixed row whose alert is gone', () => {
    const result = triage(
      reportOf([{ pluginid: '10020', riskcode: 1 }]),
      rulesOf('10038\tfixed\tHeader added.', '10020\taccepted\tNoted.'),
      OPTIONS,
    );
    expect(result.ok).toBe(true);
  });

  it('reads a risk code given as a number or as a string', () => {
    const asNumber = triage(reportOf([{ pluginid: '1', riskcode: 3 }]), rulesOf(), OPTIONS);
    const asString = triage(reportOf([{ pluginid: '1', riskcode: '3' }]), rulesOf(), OPTIONS);
    expect(asNumber.lines).toEqual(asString.lines);
    expect(asNumber.ok).toBe(false);
  });

  it('treats an alert with no usable risk code as High, never as clean', () => {
    const result = triage(reportOf([{ pluginid: '77', riskcode: 'oops' }]), rulesOf(), OPTIONS);
    expect(result.ok).toBe(false);
    expect(result.lines.join('\n')).toContain('FAIL High 77');
  });
});

describe('triage: Low and Info alerts (14 D-03)', () => {
  it('fails a Low alert and an Info alert that have no rules row', () => {
    const result = triage(
      reportOf([
        { pluginid: '10037', riskcode: 1 },
        { pluginid: '10109', riskcode: 0 },
      ]),
      rulesOf(),
      OPTIONS,
    );
    expect(result.ok).toBe(false);
    const text = result.lines.join('\n');
    expect(text).toContain('FAIL Low 10037');
    expect(text).toContain('FAIL Info 10109');
  });

  it.each(['fixed', 'accepted', 'false-alarm'])('passes a Low alert with the %s outcome', (outcome) => {
    const result = triage(
      reportOf([{ pluginid: '10037', riskcode: 1 }]),
      rulesOf(`10037\t${outcome}\tThe reason.`),
      OPTIONS,
    );
    expect(result.ok).toBe(true);
  });

  it('passes an Info alert with any valid outcome', () => {
    const result = triage(
      reportOf([{ pluginid: '10109', riskcode: 0 }]),
      rulesOf('10109\tfalse-alarm\tModern web app note.'),
      OPTIONS,
    );
    expect(result.ok).toBe(true);
  });
});

describe('triage: a skipped or empty scan is never clean (SEC-05)', () => {
  it.each([null, undefined, 'not json', 42, {}, { site: [] }, { site: 'x' }])('fails the report %j', (report) => {
    const result = triage(report, rulesOf(), OPTIONS);
    expect(result.ok).toBe(false);
    expect(result.lines.length).toBeGreaterThan(0);
  });

  it('fails a report with no site entry for the target', () => {
    const result = triage(
      reportOf([{ pluginid: '10020', riskcode: 1 }], 'https://example.invalid'),
      rulesOf('10020\taccepted\tNoted.'),
      OPTIONS,
    );
    expect(result.ok).toBe(false);
    expect(result.lines.join('\n')).toContain(TARGET);
  });

  it('passes a clean report that has a site entry and no alerts', () => {
    const result = triage(reportOf([]), rulesOf(), OPTIONS);
    expect(result.ok).toBe(true);
  });

  it('fails when the spider found fewer URLs than expected, and passes at the limit', () => {
    expect(triage(reportOf([]), rulesOf(), { ...OPTIONS, urlCount: 4 }).ok).toBe(false);
    expect(triage(reportOf([]), rulesOf(), { ...OPTIONS, urlCount: 5 }).ok).toBe(true);
  });

  it.each([undefined, Number.NaN, -1])('fails when the URL count is %s', (urlCount) => {
    const result = triage(reportOf([]), rulesOf(), { ...OPTIONS, urlCount });
    expect(result.ok).toBe(false);
  });

  it('also judges alerts on another site in the report, so nothing is dropped silently', () => {
    const report = {
      site: [
        { '@name': TARGET, alerts: [] },
        { '@name': 'https://other.invalid', alerts: [alertOf({ pluginid: '9', riskcode: 2 })] },
      ],
    };
    expect(triage(report, rulesOf(), OPTIONS).ok).toBe(false);
  });
});

describe('triage: stable output', () => {
  const alerts: readonly AlertInput[] = [
    { pluginid: '10037', riskcode: 1 },
    { pluginid: '9', riskcode: 2 },
    { pluginid: '10109', riskcode: 0 },
    { pluginid: '40012', riskcode: 3 },
    { pluginid: '100', riskcode: 2 },
    { pluginid: '10', riskcode: 1 },
  ];

  it('lists alerts by risk (High first), then by rule id as a number', () => {
    const result = triage(reportOf(alerts), rulesOf(), OPTIONS);
    const ids = result.lines
      .filter((line) => line.startsWith('FAIL'))
      .map((line) => line.split(' ').slice(1, 3).join(' '));
    expect(ids).toEqual(['High 40012', 'Medium 9', 'Medium 100', 'Low 10', 'Low 10037', 'Info 10109']);
  });

  it('prints the same text for the same alerts in any order', () => {
    const forward = triage(reportOf(alerts), rulesOf(), OPTIONS);
    const backward = triage(reportOf([...alerts].reverse()), rulesOf(), OPTIONS);
    expect(backward.lines).toEqual(forward.lines);
  });

  it('shows one line per rule id and keeps the highest risk when a rule has several alert references', () => {
    const report = {
      site: [
        {
          '@name': TARGET,
          alerts: [
            { pluginid: '10020', alertRef: '10020-2', name: 'Header', riskcode: '1' },
            { pluginid: '10020', alertRef: '10020-1', name: 'Header', riskcode: '2' },
          ],
        },
      ],
    };
    const result = triage(report, rulesOf(), OPTIONS);
    expect(result.lines.filter((line) => line.includes(' 10020 '))).toHaveLength(1);
    expect(result.lines.join('\n')).toContain('FAIL Medium 10020');
  });

  it('ends with one summary line that counts alerts and failures', () => {
    const result = triage(reportOf([{ pluginid: '10037', riskcode: 1 }]), rulesOf(), OPTIONS);
    expect(result.lines.at(-1)).toBe(`ZAP triage for ${TARGET}: 1 alert, 1 failing, 12 URLs found by the spider.`);
  });
});

describe('parseRules', () => {
  it('accepts a header-only file as no rules', () => {
    expect(parseRules(`${HEADER}\n`).size).toBe(0);
  });

  it('reads rows and ignores blank lines and # comment lines', () => {
    const rules = parseRules(
      ['# a note', HEADER, '', '10020\taccepted\t14 D-120 says so.', '10037\tfixed\tDone.'].join('\n'),
    );
    expect([...rules.keys()]).toEqual(['10020', '10037']);
    expect(rules.get('10020')).toEqual({ outcome: 'accepted', reason: '14 D-120 says so.' });
  });

  it('accepts a file with Windows line endings', () => {
    expect(parseRules(`${HEADER}\r\n10020\tfixed\tDone.\r\n`).size).toBe(1);
  });

  it('fails a duplicate rule id', () => {
    expect(() => rulesOf('10020\tfixed\tOne.', '10020\taccepted\tTwo.')).toThrow(/10020.*more than once/);
  });

  it('fails an unknown outcome', () => {
    expect(() => rulesOf('10020\tignored\tWhy not.')).toThrow(/outcome/);
  });

  it('fails an empty reason', () => {
    expect(() => rulesOf('10020\tfixed\t   ')).toThrow(/reason/);
    expect(() => rulesOf('10020\tfixed')).toThrow(/3 columns/);
  });

  it('fails a rule id that is not a number', () => {
    expect(() => rulesOf('abc\tfixed\tReason.')).toThrow(/rule id/);
  });

  it('fails a file with no header row, or the wrong one', () => {
    expect(() => parseRules('10020\tfixed\tReason.')).toThrow(/header/);
    expect(() => parseRules('')).toThrow(/header/);
    expect(() => parseRules('rule\toutcome\treason')).toThrow(/header/);
  });
});

describe('spiderUrlCount', () => {
  it('reads the count from the spider job line of the ZAP log', () => {
    expect(spiderUrlCount('Job requestor started\nJob spider found 17 URLs\nJob passiveScan-wait started')).toBe(17);
    expect(spiderUrlCount('Job spider found 1 URL')).toBe(1);
  });

  it('returns null when the log has no count, so the triage fails closed', () => {
    expect(spiderUrlCount('')).toBeNull();
    expect(spiderUrlCount('Job spider started\nJob spider finished')).toBeNull();
  });
});

describe('runCli: node web/scripts/zap-triage.mjs <report.json> <rules.tsv> <target> <minUrls> <urlCount | zap.log>', () => {
  const CLEAN = JSON.stringify(reportOf([{ pluginid: '10037', riskcode: 1 }]));
  const RULES = `${HEADER}\n10037\taccepted\tNoted.\n`;

  function run(
    args: readonly string[],
    files: Readonly<Record<string, string>>,
  ): { readonly code: number; readonly output: string } {
    const written: string[] = [];
    const code = runCli(
      args,
      (file) => {
        const text = files[file];
        if (text === undefined) {
          throw new Error('no such file');
        }
        return text;
      },
      (text) => written.push(text),
    );
    return { code, output: written.join('\n') };
  }

  it('exits 0 for a clean report with the URL count given as a number', () => {
    const { code, output } = run(['report.json', 'rules.tsv', TARGET, '5', '12'], {
      'report.json': CLEAN,
      'rules.tsv': RULES,
    });
    expect(code).toBe(0);
    expect(output).toContain('PASS Low 10037');
  });

  it('reads the URL count from the ZAP log when the last argument is a file', () => {
    const files = { 'report.json': CLEAN, 'rules.tsv': RULES, 'zap.log': 'Job spider found 9 URLs\n' };
    expect(run(['report.json', 'rules.tsv', TARGET, '5', 'zap.log'], files).code).toBe(0);
    expect(run(['report.json', 'rules.tsv', TARGET, '10', 'zap.log'], files).code).toBe(1);
  });

  it('fails closed when the log cannot be read or has no count', () => {
    expect(
      run(['report.json', 'rules.tsv', TARGET, '5', 'missing.log'], { 'report.json': CLEAN, 'rules.tsv': RULES }).code,
    ).toBe(1);
    expect(
      run(['report.json', 'rules.tsv', TARGET, '5', 'zap.log'], {
        'report.json': CLEAN,
        'rules.tsv': RULES,
        'zap.log': 'nothing here',
      }).code,
    ).toBe(1);
  });

  it('exits 1 for a missing, unreadable or empty report', () => {
    expect(run(['report.json', 'rules.tsv', TARGET, '5', '12'], { 'rules.tsv': RULES }).code).toBe(1);
    expect(
      run(['report.json', 'rules.tsv', TARGET, '5', '12'], { 'report.json': 'not json', 'rules.tsv': RULES }).code,
    ).toBe(1);
    expect(run(['report.json', 'rules.tsv', TARGET, '5', '12'], { 'report.json': '{}', 'rules.tsv': RULES }).code).toBe(
      1,
    );
  });

  it('exits 1 and says why when the rules file is missing or invalid', () => {
    const missing = run(['report.json', 'rules.tsv', TARGET, '5', '12'], { 'report.json': CLEAN });
    expect(missing.code).toBe(1);
    expect(missing.output).toContain('rules file');
    const invalid = run(['report.json', 'rules.tsv', TARGET, '5', '12'], {
      'report.json': CLEAN,
      'rules.tsv': `${HEADER}\n1\tbad\tx\n`,
    });
    expect(invalid.code).toBe(1);
    expect(invalid.output).toContain('outcome');
  });

  it('exits 1 with the usage line for the wrong arguments', () => {
    const { code, output } = run(['report.json'], {});
    expect(code).toBe(1);
    expect(output).toContain('Usage: node web/scripts/zap-triage.mjs');
    expect(
      run(['report.json', 'rules.tsv', TARGET, 'many', '12'], { 'report.json': CLEAN, 'rules.tsv': RULES }).code,
    ).toBe(1);
  });
});
