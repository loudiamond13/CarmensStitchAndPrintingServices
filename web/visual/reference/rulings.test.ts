// @vitest-environment node
// Pins the test-only owner-rulings layer of the parity reference (WEB-02, D-33, UI-SPEC "Intentional differences").
// The look-equality proof holds the Tailwind implementation to the verbatim spec CSS plus exactly this file, so:
//   - every owner look ruling has its own commented rule group, and the comment names the decision ID;
//   - D-38 has nothing here (the phone list-card separator stays exactly as the approved CSS renders it);
//   - every selector names a spec class (.csp-* or .s-*), except inside the O-6 reduced-motion block and the PERF-05
//     font faces and font-stack tokens, so the layer can only ever restyle the frozen reference;
//   - the PERF-05 faces and stacks are identical to the shipped web/src/ui/base.css;
//   - nothing in the app imports it.
import { readdirSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';

const here = path.dirname(fileURLToPath(import.meta.url));
const rulingsCss = readFileSync(path.join(here, 'rulings.css'), 'utf8');
const baseCss = readFileSync(path.resolve(here, '../../src/ui/base.css'), 'utf8');

/** The rulings the layer must carry, as the leading words of their group comments. */
const RULING_IDS = [
  'D-01',
  'D-02',
  'D-02 FYI-01',
  'D-03',
  'D-05',
  'D-27',
  'D-31 O-3',
  'O-6',
  'D-31 D-BL-02',
  'WEB-09',
  'PERF-05',
  'D-39',
  'D-41 R2-01',
  'D-41 R2-02',
  'D-41 R2-03',
  'D-42',
  'OQ-5',
  'D-51',
  'WR-20',
  'OQ-8',
  'OQ-9',
  'P5 D-35',
  'P5 long-text',
  'D-60',
  'D-63',
  'D-107',
  'D-131',
  '14 D-117',
] as const;

interface Group {
  /** The comment right before the group (trimmed), or null when the group has none of its own. */
  readonly comment: string | null;
  /** The selector list or the at-rule prelude. */
  readonly prelude: string;
  /** The text between the braces. */
  readonly body: string;
}

/** Splits CSS into its top-level groups, keeping the comment that directly precedes each one. */
function groupsOf(css: string): Group[] {
  const groups: Group[] = [];
  let comment: string | null = null;
  let i = 0;
  while (i < css.length) {
    if (css.startsWith('/*', i)) {
      const end = css.indexOf('*/', i + 2);
      comment = css.slice(i + 2, end).trim();
      i = end + 2;
      continue;
    }
    if (/\s/.test(css.charAt(i))) {
      i += 1;
      continue;
    }
    const open = css.indexOf('{', i);
    let depth = 0;
    let close = open;
    for (; close < css.length; close += 1) {
      const char = css.charAt(close);
      if (char === '{') {
        depth += 1;
      } else if (char === '}') {
        depth -= 1;
        if (depth === 0) {
          break;
        }
      }
    }
    groups.push({ comment, prelude: css.slice(i, open).trim(), body: css.slice(open + 1, close) });
    comment = null;
    i = close + 1;
  }
  return groups;
}

/** The most specific ruling ID a comment starts with, or null. */
function rulingOf(comment: string | null): string | null {
  if (comment === null) {
    return null;
  }
  const matches = RULING_IDS.filter((id) => comment === id || comment.startsWith(`${id} `));
  return matches.sort((a, b) => b.length - a.length)[0] ?? null;
}

const normalize = (text: string): string => text.replace(/\s+/g, ' ').trim();
const selectorsOf = (prelude: string): string[] => prelude.split(',').map((selector) => normalize(selector));
const SPEC_CLASS = /\.(?:csp|s)-[a-z]/;

const groups = groupsOf(rulingsCss);
const byRuling = (id: string): Group[] => groups.filter((group) => rulingOf(group.comment) === id);
const declarations = (id: string): string =>
  byRuling(id)
    .map((group) => normalize(group.body))
    .join(' | ');

describe('rulings.css: one commented rule group per owner ruling', () => {
  it.each(RULING_IDS)('has a rule group whose comment starts with %s', (id) => {
    expect(byRuling(id).length).toBeGreaterThan(0);
  });

  it('starts every rule group with a comment that names its decision ID', () => {
    const unnamed = groups.filter((group) => rulingOf(group.comment) === null).map((group) => group.prelude);

    expect(unnamed).toEqual([]);
  });

  it('has nothing for D-38: the phone list-card separator stays as the approved CSS renders it', () => {
    expect(rulingsCss).not.toContain('D-38');
  });

  it('has no rule group for D-40 (text only): the header says the WalkInOrderCard pair writes "Walk-in customer"', () => {
    const header = rulingsCss.slice(0, rulingsCss.indexOf('*/'));

    expect(groups.filter((group) => group.comment?.startsWith('D-40') === true)).toEqual([]);
    expect(normalize(header)).toContain('D-40');
    expect(normalize(header)).toContain('WalkInOrderCard');
    expect(normalize(header)).toContain('"Walk-in customer"');
  });

  it('has no rule group for D-41 R2-06 (text only): the header says the OrderTotals and OrderCard overrides write "Subtotal"', () => {
    const header = rulingsCss.slice(0, rulingsCss.indexOf('*/'));

    expect(groups.filter((group) => group.comment?.startsWith('D-41 R2-06') === true)).toEqual([]);
    expect(normalize(header)).toContain('D-41 R2-06');
    expect(normalize(header)).toContain('OrderTotals');
    expect(normalize(header)).toContain('OrderCard');
    expect(normalize(header)).toContain('"Subtotal"');
  });
});

describe('rulings.css: the layer can only restyle the frozen reference', () => {
  it('names a spec class in every selector outside the O-6 block and the PERF-05 font rules', () => {
    const offenders: string[] = [];
    for (const group of groups) {
      const ruling = rulingOf(group.comment);
      if (group.prelude === '@font-face' || group.prelude === ':root') {
        if (ruling !== 'PERF-05') {
          offenders.push(`${group.prelude} outside PERF-05`);
        }
        continue;
      }
      if (group.prelude.startsWith('@media (prefers-reduced-motion')) {
        if (ruling !== 'O-6') {
          offenders.push(`${group.prelude} outside O-6`);
        }
        continue;
      }
      const rules = group.prelude.startsWith('@') ? groupsOf(group.body) : [group];
      for (const rule of rules) {
        offenders.push(...selectorsOf(rule.prelude).filter((selector) => !SPEC_CLASS.test(selector)));
      }
    }

    expect(offenders).toEqual([]);
  });

  it('sets only the two font-stack tokens on :root (PERF-05)', () => {
    const root = groups.filter((group) => group.prelude === ':root');
    const properties = root.flatMap((group) =>
      group.body
        .split(';')
        .map((declaration) => declaration.split(':')[0]?.trim() ?? '')
        .filter((property) => property !== ''),
    );

    expect(properties.sort()).toEqual(['--font-display', '--font-sans']);
  });

  it('is imported by the reference stylesheet only, never by the app', () => {
    // Shipped app sources only: test files may name the file in lint fixtures.
    const appFiles = readdirSync(path.resolve(here, '../../src'), { recursive: true, encoding: 'utf8' }).filter(
      (file) => /\.(?:css|tsx?)$/.test(file) && !/\.test\.tsx?$/.test(file),
    );
    const importers = appFiles.filter((file) =>
      /^\s*(?:@import|import)\b[^;\n]*rulings\.css/m.test(readFileSync(path.resolve(here, '../../src', file), 'utf8')),
    );

    expect(importers).toEqual([]);
    expect(readFileSync(path.join(here, 'reference.css'), 'utf8')).toContain('@import "./rulings.css";');
  });
});

describe('rulings.css: the PERF-05 faces and stacks are identical to web/src/ui/base.css', () => {
  const tokenOf = (css: string, name: string): string =>
    normalize(new RegExp(`${name}:\\s*([^;]+);`).exec(css)?.[1] ?? `missing ${name}`);
  // The fallback faces only: base.css also holds the brand faces (R-33, D-120), which the reference loads from
  // @fontsource itself (fonts-subset.test.ts checks those).
  const facesOf = (css: string): string[] =>
    groupsOf(css)
      .filter((group) => group.prelude === '@font-face' && /font-family:\s*"[^"]* Fallback"/.test(group.body))
      .map((group) => normalize(group.body));

  it('declares the same metric-matched fallback faces', () => {
    expect(facesOf(baseCss)).toHaveLength(3);
    expect(facesOf(rulingsCss)).toEqual(facesOf(baseCss));
  });

  it('declares the same font stacks', () => {
    expect(tokenOf(rulingsCss, '--font-display')).toBe(tokenOf(baseCss, '--font-display'));
    expect(tokenOf(rulingsCss, '--font-sans')).toBe(tokenOf(baseCss, '--font-sans'));
  });
});

describe('rulings.css: each ruling restyles what the owner ruled on', () => {
  it('D-01: phone text inputs in the search box, toolbar and item rows are 16px', () => {
    const phone = byRuling('D-01').filter((group) => group.prelude === '@container pg (max-width: 767px)');
    const rules = phone.flatMap((group) => groupsOf(group.body));

    expect(rules.flatMap((rule) => selectorsOf(rule.prelude)).sort()).toEqual(
      ['.csp-search input', '.s-item .csp-input', '.s-search-box input', '.s-toolbar .csp-input'].sort(),
    );
    expect(rules.map((rule) => normalize(rule.body))).toEqual(['font-size: 16px;']);
  });

  it('D-02: inactive rows sit on --surface-2 (cells, and the phone card) with no opacity', () => {
    const css = declarations('D-02');

    expect(byRuling('D-02').map((group) => group.prelude)).toEqual([
      '.s-rt tbody tr.is-inactive > td',
      '@container pg (max-width: 767px)',
    ]);
    expect(css).toContain('background: var(--surface-2);');
    expect(css).toContain('.s-rt tbody tr.is-inactive');
    expect(css).not.toContain('opacity');
  });

  it('D-02 FYI-01: the five faded spec texts render at full opacity', () => {
    const [group] = byRuling('D-02 FYI-01');

    expect(selectorsOf(group?.prelude ?? '').sort()).toEqual(
      ['.csp-input::placeholder', '.csp-nav-tag', '.s-bigbtn span', '.s-cut-accent .s-lead', '.s-pill-count'].sort(),
    );
    expect(normalize(group?.body ?? '')).toBe('opacity: 1;');
  });

  it('D-03: the current or selected tab, site link, sidebar item and tab-bar item are 700, and the checkbox has its cue', () => {
    const bold = byRuling('D-03').find((group) => normalize(group.body) === 'font-weight: 700;');
    const css = declarations('D-03');

    expect(selectorsOf(bold?.prelude ?? '').sort()).toEqual(
      ['.csp-nav.is-on', '.csp-site-link.is-on', '.csp-tab.is-on', '.s-tab-i.is-on'].sort(),
    );
    expect(css).toContain('border: 2px solid var(--ink);');
    expect(css).toContain('background: var(--accent);');
    expect(css).toContain('border-bottom: 2px solid var(--on-accent);');
    expect(css).toContain('outline: 2px solid var(--focus);');
  });

  it('D-05: the thumb grip and actions show on focus within the thumb and always on touch', () => {
    const preludes = byRuling('D-05').map((group) => group.prelude);

    expect(preludes).toContain('.csp-thumb:focus-within .csp-thumb-grip');
    expect(preludes).toContain('@media (hover: none)');
    expect(declarations('D-05')).toContain('opacity: 1;');
  });

  it('D-27: the Logout button.csp-nav drops the button look and keeps the link alignment and cursor', () => {
    const [group] = byRuling('D-27');

    expect(group?.prelude).toBe('button.csp-nav');
    expect(normalize(group?.body ?? '')).toBe('appearance: none; border-width: 0; text-align: start; cursor: pointer;');
  });

  it('D-27: the reference Logout link states its pointer cursor (WebKit reports a link hand as auto), nothing else', () => {
    const groupsOfD27 = byRuling('D-27');

    expect(groupsOfD27).toHaveLength(2);
    expect(groupsOfD27[1]?.prelude).toBe('.csp-sidebar-foot > a.csp-nav');
    expect(normalize(groupsOfD27[1]?.body ?? '')).toBe('cursor: pointer;');
    expect(normalize(groupsOfD27[1]?.comment ?? '')).toContain('changes nothing anyone sees in any engine');
  });

  it('D-31 O-3: the current public drawer link is italic', () => {
    const [group] = byRuling('D-31 O-3');

    expect(group?.prelude).toBe('.csp-site-dlink.is-on');
    expect(normalize(group?.body ?? '')).toBe('font-style: italic;');
  });

  it('O-6: reduced motion stops the skeleton shimmer and the modal and toast entry animations', () => {
    const [group] = byRuling('O-6');
    const rules = groupsOf(group?.body ?? '');

    expect(group?.prelude).toBe('@media (prefers-reduced-motion: reduce)');
    expect(rules.flatMap((rule) => selectorsOf(rule.prelude)).sort()).toEqual(
      ['.csp-modal', '.csp-overlay', '.csp-skel', '.csp-toast'].sort(),
    );
    expect(rules.map((rule) => normalize(rule.body))).toEqual(['animation: none;']);
  });

  it('P5 long-text: the sidebar chip and the top bar user button cut a long name short on one line, the user cell name column may shrink, a phone card value wraps anywhere, and a select clips a long chosen option', () => {
    const groupsOfLongText = byRuling('P5 long-text');
    const phone = groupsOfLongText.filter((group) => group.prelude === '@container pg (max-width: 767px)');
    const phoneRules = phone.flatMap((group) => groupsOf(group.body));

    expect(groupsOfLongText.map((group) => normalize(group.prelude))).toEqual([
      '.csp-sidebar-user > div',
      '.csp-sidebar-user strong, .csp-usermenu-text strong',
      '.csp-usermenu-text',
      '.csp-cell-user > span:last-child',
      '@container pg (max-width: 767px)',
      '.csp-select select',
    ]);
    expect(groupsOfLongText.slice(0, 4).map((group) => normalize(group.body))).toEqual([
      'min-width: 0;',
      'overflow: hidden; text-overflow: ellipsis; white-space: nowrap;',
      'max-width: 200px;',
      'min-width: 0; overflow-wrap: anywhere;',
    ]);
    expect(phoneRules.map((rule) => [rule.prelude, normalize(rule.body)])).toEqual([
      ['.s-rt td', 'overflow-wrap: anywhere;'],
      ['.s-rt td::before', 'overflow-wrap: normal;'],
    ]);
    expect(normalize(groupsOfLongText[5]?.body ?? '')).toBe('overflow: hidden;');
  });

  it('D-31 D-BL-02: the Manager tag is hidden on the current sidebar row', () => {
    const [group] = byRuling('D-31 D-BL-02');

    expect(group?.prelude).toBe('.csp-nav.is-on .csp-nav-tag');
    expect(normalize(group?.body ?? '')).toBe('display: none;');
  });

  it('D-39: a zero KpiCard figure (marked data-zero by the DimmedZeroKpi pair) is --ink-subtle, colour only', () => {
    const groupsOfD39 = byRuling('D-39');

    expect(groupsOfD39.map((group) => group.prelude)).toEqual(['.csp-kpi-value[data-zero]']);
    expect(normalize(groupsOfD39[0]?.body ?? '')).toBe('color: var(--ink-subtle);');
  });

  it('D-41 R2-01: the admin Topbar search box may shrink below its content, nothing else', () => {
    const groupsOfR201 = byRuling('D-41 R2-01');

    expect(groupsOfR201.map((group) => group.prelude)).toEqual(['.csp-search']);
    expect(normalize(groupsOfR201[0]?.body ?? '')).toBe('min-width: 0;');
  });

  it('D-41 R2-02: the list table frame contains its paint, except inside the phone page container', () => {
    const groupsOfR202 = byRuling('D-41 R2-02');
    const phone = groupsOfR202.filter((group) => group.prelude === '@container pg (max-width: 767px)');
    const phoneRules = phone.flatMap((group) => groupsOf(group.body));

    expect(groupsOfR202.map((group) => group.prelude)).toEqual(['.s-rt-wrap', '@container pg (max-width: 767px)']);
    expect(normalize(groupsOfR202[0]?.body ?? '')).toBe('contain: paint;');
    expect(phoneRules.map((rule) => [rule.prelude, normalize(rule.body)])).toEqual([['.s-rt-wrap', 'contain: none;']]);
  });

  it('D-41 R2-03: the list search box turns its own 1px border --focus on focus-within, nothing else', () => {
    const groupsOfR203 = byRuling('D-41 R2-03');

    expect(groupsOfR203.map((group) => group.prelude)).toEqual(['.s-search-box:focus-within']);
    expect(normalize(groupsOfR203[0]?.body ?? '')).toBe('border-color: var(--focus);');
  });

  it('D-60: the list search box is 42px tall, matching a toolbar field box, nothing else', () => {
    const groupsOfD60 = byRuling('D-60');

    expect(groupsOfD60.map((group) => group.prelude)).toEqual(['.s-search-box']);
    expect(normalize(groupsOfD60[0]?.body ?? '')).toBe('height: 42px;');
  });

  it('D-63: the dropdown fills on enabled hover, darkens its chevron on enabled hover and focus, and goes dark scheme in Espresso, nothing else', () => {
    const groupsOfD63 = byRuling('D-63');

    expect(groupsOfD63.map((group) => [selectorsOf(group.prelude), normalize(group.body)])).toEqual([
      [['.csp-select:has(select:enabled):hover:not(:focus-within)'], 'background: var(--surface-3);'],
      [
        ['.csp-select:has(select:enabled):hover .csp-select-chev', '.csp-select:focus-within .csp-select-chev'],
        'color: var(--ink);',
      ],
      [['[data-theme="dark"] .csp-select'], 'color-scheme: dark;'],
    ]);
  });

  it('D-42: the Overlay region is a column whose ::before spacer (124px, 96px on phones) shrinks before the dialog does, and the backdrop scrolls', () => {
    const groupsOfD42 = byRuling('D-42');
    const phone = groupsOfD42.filter((group) => group.prelude === '@container pg (max-width: 767px)');
    const phoneRules = phone.flatMap((group) => groupsOf(group.body));

    expect(groupsOfD42.map((group) => group.prelude)).toEqual([
      '.s-overlay',
      '.s-overlay::before',
      '.s-overlay > *',
      '@container pg (max-width: 767px)',
    ]);
    expect(normalize(groupsOfD42[0]?.body ?? '')).toBe(
      'flex-direction: column; justify-content: flex-start; align-items: center; padding-top: var(--space-4); overflow-y: auto;',
    );
    expect(normalize(groupsOfD42[1]?.body ?? '')).toBe('content: ""; flex: 0 1 124px;');
    expect(normalize(groupsOfD42[2]?.body ?? '')).toBe('flex-shrink: 0;');
    expect(phoneRules.map((rule) => [rule.prelude, normalize(rule.body)])).toEqual([
      ['.s-overlay', 'padding-top: 0;'],
      ['.s-overlay::before', 'flex-basis: 96px;'],
    ]);
  });

  it('D-107: the window footer buttons wrap onto a second row when they do not fit, nothing else', () => {
    const groupsOfD107 = byRuling('D-107');

    expect(groupsOfD107.map((group) => group.prelude)).toEqual(['.csp-modal-foot']);
    expect(normalize(groupsOfD107[0]?.body ?? '')).toBe('flex-wrap: wrap;');
  });

  it('OQ-5: the sign-in small link, checkbox label and back link get the invisible 44px ::before tap area, nothing else', () => {
    const groupsOfOq5 = byRuling('OQ-5');
    const selectors = groupsOfOq5.flatMap((group) => selectorsOf(group.prelude));

    expect(selectors.sort()).toEqual(
      [
        '.s-login-card .s-back',
        '.s-login-card .s-back::before',
        '.s-login-card .s-check',
        '.s-login-card .s-check::before',
        '.s-login-card .s-link',
        '.s-login-card .s-link::before',
      ].sort(),
    );
    expect(declarations('OQ-5')).toContain('position: relative;');
    expect(declarations('OQ-5')).toContain(
      'content: ""; position: absolute; inset: 50% 0 auto 0; height: 44px; transform: translateY(-50%);',
    );
  });

  it('D-51: the row action group puts 8px between its buttons and each button gets the invisible 44px ::before tap area, nothing else', () => {
    const groupsOfD51 = byRuling('D-51');

    expect(groupsOfD51.map((group) => group.prelude)).toEqual([
      '.s-acts',
      '.s-acts .s-iconbtn',
      '.s-acts .s-iconbtn::before',
    ]);
    expect(groupsOfD51.map((group) => normalize(group.body))).toEqual([
      'gap: 8px;',
      'position: relative;',
      'content: ""; position: absolute; top: 50%; left: 50%; width: 44px; height: 44px; transform: translate(-50%, -50%);',
    ]);
  });

  it('14 D-117: the footer Staff Login link gets the 14 D-51 invisible 44px-tall ::before tap area, nothing else', () => {
    const groupsOfD117 = byRuling('14 D-117');

    expect(groupsOfD117.map((group) => group.prelude)).toEqual(['.s-foot .s-staff', '.s-foot .s-staff::before']);
    expect(groupsOfD117.map((group) => normalize(group.body))).toEqual([
      'position: relative;',
      'content: ""; position: absolute; inset: 50% 0 auto 0; height: 44px; transform: translateY(-50%);',
    ]);
  });

  it('D-131: the public phone menu slides in, its items rise in and the burger icon turns, nothing else', () => {
    const groupsOfD131 = byRuling('D-131');

    expect(groupsOfD131.map((group) => group.prelude)).toEqual([
      '.csp-site-drawer',
      '.csp-site-drawer > *',
      '.csp-site-header.is-open .csp-site-burger svg',
    ]);
    expect(groupsOfD131.map((group) => normalize(group.body))).toEqual([
      'animation: csp-site-drawer-in 0.45s ease-out;',
      'animation: csp-site-link-in 0.3s ease-out both;',
      'animation: csp-burger-turn 0.2s ease-out;',
    ]);
  });

  it('WR-20: the sidebar toggle, the phone menu button and the user menu get an invisible ::before tap area, nothing else', () => {
    const groupsOfWr20 = byRuling('WR-20');

    expect(groupsOfWr20.map((group) => selectorsOf(group.prelude))).toEqual([
      ['.csp-sidebar .csp-iconbtn', '.csp-topbar-menu'],
      ['.csp-sidebar .csp-iconbtn::before', '.csp-topbar-menu::before'],
      ['.csp-usermenu'],
      ['.csp-usermenu::before'],
    ]);
    expect(groupsOfWr20.map((group) => normalize(group.body))).toEqual([
      'position: relative;',
      'content: ""; position: absolute; top: 50%; left: 50%; width: 44px; height: 44px; transform: translate(-50%, -50%);',
      'position: relative;',
      'content: ""; position: absolute; inset: 50% 0 auto 0; height: 44px; transform: translateY(-50%);',
    ]);
  });

  it('OQ-8: the sign-in brand panel keeps the dot mesh the spec text asks for (the approved render lost it), nothing else', () => {
    const groupsOfOq8 = byRuling('OQ-8');

    expect(groupsOfOq8.map((group) => group.prelude)).toEqual(['.s-login-brand.s-mesh']);
    expect(
      normalize(groupsOfOq8[0]?.body ?? '')
        .replace(/\( /g, '(')
        .replace(/ \)/g, ')'),
    ).toBe(
      'background-image: radial-gradient(circle at 1px 1px, color-mix(in srgb, var(--ink) 9%, transparent) 1px, transparent 1.6px); background-size: 6px 6px;',
    );
  });

  it('OQ-9: the brand panel reserves a bottom zone for the slab, so the eyebrow and the headline never sit on it', () => {
    const groupsOfOq9 = byRuling('OQ-9');
    const rulesOf = (prelude: string) =>
      groupsOfOq9
        .filter((group) => group.prelude === prelude)
        .flatMap((group) => groupsOf(group.body))
        .map((rule) => [selectorsOf(rule.prelude).join(', '), normalize(rule.body)]);

    // Desktop and tablet (the base): a 32px gap, 324px of bottom padding, a 300px slab at the bottom, the numeral in the zone.
    const base = groupsOfOq9
      .filter((group) => !group.prelude.startsWith('@'))
      .map((group) => [selectorsOf(group.prelude).join(', '), normalize(group.body)]);
    expect(base).toEqual([
      ['.s-login-brand', 'gap: var(--space-8); padding-bottom: 324px;'],
      ['.s-login-slab, .s-login-bands', 'bottom: 0; height: 300px;'],
      ['.s-login-num', 'bottom: 24px;'],
    ]);
    // Tablet pages: a 180px slab, 204px of bottom padding, a 160px numeral.
    expect(rulesOf('@container pg (min-width: 768px) and (max-width: 1023px)')).toEqual([
      ['.s-login-brand', 'padding-bottom: 204px;'],
      ['.s-login-slab, .s-login-bands', 'height: 180px;'],
      ['.s-login-num', 'font-size: 160px; bottom: 16px;'],
    ]);
    // Phone pages keep App. C exactly (the quote is hidden there).
    expect(rulesOf('@container pg (max-width: 767px)')).toEqual([
      ['.s-login-brand', 'padding-bottom: var(--space-6);'],
      ['.s-login-slab, .s-login-bands', 'bottom: -6%; height: 80%;'],
      ['.s-login-num', 'bottom: 10%;'],
    ]);
  });

  it('WEB-09: an aria-disabled button looks like the disabled button and never nudges or hovers', () => {
    const preludes = byRuling('WEB-09').map((group) => group.prelude);

    expect(preludes).toContain('.csp-btn[aria-disabled="true"]');
    expect(preludes).toContain('.csp-btn[aria-disabled="true"]:active');
    expect(declarations('WEB-09')).toContain('opacity: 0.45; cursor: not-allowed;');
    for (const variant of ['primary', 'secondary', 'ghost', 'danger', 'ghost-danger']) {
      expect(preludes).toContain(`.csp-btn-${variant}[aria-disabled="true"]:hover`);
    }
  });
});
