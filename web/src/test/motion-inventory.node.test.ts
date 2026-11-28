// @vitest-environment node
// Reduced-motion source audit (PERF-07, UI-SPEC W4, 14 D-30). Walks web/src and checks every motion in the code:
//   - each animate-* class string holds a motion-reduce partner for each animation it starts (animate-none);
//     the only exception is the button's pending spinner, which keeps its slow turn (D-30);
//   - each smooth scroll is a ternary that picks auto or instant when the device asks for reduced motion;
//   - each transition is stopped by the base.css rule, so none sits on a pseudo-element, which that rule cannot reach.
// The scanner is a function, so the first cases plant bad samples and prove it reports them.
import { readdirSync, readFileSync } from 'node:fs';
import { join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';

const srcDir = fileURLToPath(new URL('../', import.meta.url));
const GENERATED = join(srcDir, 'types', 'api.generated.ts');

/** D-30: the one animation that may run under reduced motion, by file and by its slow-turn partner class. */
const SPINNER_FILE = 'components/actions/button.recipe.ts';
const SPINNER_PARTNER = 'motion-reduce:[animation-duration:2.4s]';

const STRING_LITERAL = /'(?:[^'\\\n]|\\.)*'|"(?:[^"\\\n]|\\.)*"|`(?:[^`\\]|\\.)*`/g;
const PSEUDO_VARIANT = /(^|:)(before|after|placeholder|file|marker|backdrop|selection|first-line|first-letter):/;

/** The text with whole-line and trailing comments blanked, so line numbers stay true and prose is not read as code. */
function withoutComments(text: string): string {
  return text
    .split(/\r?\n/)
    .map((line) => (/^\s*(\/\/|\/\*|\*)/.test(line) ? '' : line.replace(/\s\/\/\s.*$/, '')))
    .join('\n');
}

function lineOf(text: string, index: number): number {
  return text.slice(0, index).split('\n').length;
}

/** The animation utilities in a class string: each token that starts an animation, with its variant prefix. */
function animationTokens(classes: string): { token: string; prefix: string }[] {
  return classes
    .split(/\s+/)
    .filter((token) => !token.startsWith('motion-reduce:'))
    .flatMap((token) => {
      const match = /^(.*?)animate-(?!none$)[\w-]+$/.exec(token);
      return match === null ? [] : [{ token, prefix: match[1] ?? '' }];
    });
}

/** Every motion finding in one source file, as `path:line reason`. An empty list means the file is clean. */
export function scanSource(path: string, text: string): string[] {
  const code = withoutComments(text);
  const findings: string[] = [];
  const reduceNames = new Set(
    [
      ...code.matchAll(/const (\w+)\s*=\s*window\.matchMedia\(\s*'\(prefers-reduced-motion: reduce\)'\s*\)\.matches/g),
    ].map((match) => match[1]),
  );

  for (const match of code.matchAll(STRING_LITERAL)) {
    const literal = match[0];
    const at = `${path}:${String(lineOf(code, match.index))}`;
    const classes = literal.slice(1, -1);
    for (const { token, prefix } of animationTokens(classes)) {
      const partners = [`motion-reduce:${prefix}animate-none`];
      const isSpinner = path.endsWith(SPINNER_FILE) && token === 'animate-csp-spin';
      if (isSpinner) {
        partners.push(SPINNER_PARTNER);
      }
      if (!partners.some((partner) => classes.split(/\s+/).includes(partner))) {
        findings.push(`${at} ${token} has no motion-reduce partner`);
      }
    }
    if (/\bscroll-smooth\b|scroll-behavior/.test(classes)) {
      findings.push(`${at} sets smooth scrolling in a class string`);
    }
    for (const token of classes.split(/\s+/)) {
      if (/(^|:|\])transition(-|$)/.test(token) || token.includes('[transition:')) {
        if (PSEUDO_VARIANT.test(token) && !token.startsWith('motion-reduce:')) {
          findings.push(`${at} ${token} is a transition on a pseudo-element, which the base.css rule does not reach`);
        }
      }
    }
  }

  for (const match of code.matchAll(/['"`]smooth['"`]/g)) {
    const around = code.slice(Math.max(0, match.index - 60), match.index + match[0].length);
    const ternary = /behavior:\s*(\w+)\s*\?\s*'(?:auto|instant)'\s*:\s*['"`]smooth['"`]$/.exec(around);
    if (ternary === null || !reduceNames.has(ternary[1])) {
      findings.push(
        `${path}:${String(lineOf(code, match.index))} smooth scroll is not switched off under reduced motion`,
      );
    }
  }
  return findings;
}

/** True when the stylesheet stops every transition under reduced motion with an important rule on `*`. */
export function stopsTransitions(css: string): boolean {
  return /@media\s*\(prefers-reduced-motion:\s*reduce\)\s*\{\s*\*\s*\{[^}]*transition-duration:\s*0s\s*!important/.test(
    css,
  );
}

const filesUnder = (dir: string): string[] =>
  readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const path = join(dir, entry.name);
    return entry.isDirectory() ? filesUnder(path) : [path];
  });

const sourceFiles = filesUnder(srcDir).filter(
  (path) => /\.tsx?$/.test(path) && !/\.test\.tsx?$/.test(path) && !path.endsWith('.d.ts') && path !== GENERATED,
);

describe('the scanner has teeth', () => {
  it('reports an animation class with no motion-reduce partner', () => {
    expect(scanSource('a.ts', "const x = 'animate-csp-fade rounded';")).toEqual([
      'a.ts:1 animate-csp-fade has no motion-reduce partner',
    ]);
  });

  it('accepts an animation with its partner, also in a multi-line template and with a variant', () => {
    const text =
      'const x = `\n  animate-csp-fade data-[state=closed]:animate-csp-fade-out\n  motion-reduce:animate-none motion-reduce:data-[state=closed]:animate-none\n`;';
    expect(scanSource('a.ts', text)).toEqual([]);
  });

  it('reports a variant animation whose partner covers only the plain one', () => {
    expect(
      scanSource(
        'a.ts',
        "const x = 'animate-csp-fade data-[state=closed]:animate-csp-fade-out motion-reduce:animate-none';",
      ),
    ).toEqual(['a.ts:1 data-[state=closed]:animate-csp-fade-out has no motion-reduce partner']);
  });

  it('allows the slow spinner turn only in the button recipe', () => {
    const text = `const x = 'animate-csp-spin ${SPINNER_PARTNER}';`;
    expect(scanSource(`web/src/${SPINNER_FILE}`, text)).toEqual([]);
    expect(scanSource('web/src/modules/other.recipe.ts', text)).toEqual([
      'web/src/modules/other.recipe.ts:1 animate-csp-spin has no motion-reduce partner',
    ]);
  });

  it('reports a smooth scroll that ignores the setting, and one that reads an unknown name', () => {
    expect(scanSource('a.ts', "node.scrollIntoView({ behavior: 'smooth' });")).toHaveLength(1);
    expect(scanSource('a.ts', "node.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth' });")).toHaveLength(1);
  });

  it('accepts a smooth scroll that picks auto or instant when the device asks for less motion', () => {
    const query = "const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;\n";
    expect(scanSource('a.ts', `${query}node.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth' });`)).toEqual([]);
    expect(scanSource('a.ts', `${query}node.scrollTo({ behavior: reduce ? 'instant' : 'smooth' });`)).toEqual([]);
  });

  it('reports smooth scrolling set by a class and a transition on a pseudo-element', () => {
    expect(scanSource('a.ts', "const x = 'scroll-smooth';")).toHaveLength(1);
    expect(scanSource('a.ts', "const x = 'before:transition-transform';")).toHaveLength(1);
    expect(scanSource('a.ts', "const x = 'transition-transform motion-reduce:transition-none';")).toEqual([]);
  });

  it('ignores motion named in comments', () => {
    expect(scanSource('a.ts', "// 'animate-csp-fade' and 'smooth'\n/** behavior: 'smooth' */\nconst y = 1;")).toEqual(
      [],
    );
  });

  it('reads the base.css rule only when it stops every transition', () => {
    expect(
      stopsTransitions(
        '@media (prefers-reduced-motion: reduce) {\n  * {\n    transition-duration: 0s !important;\n  }\n}',
      ),
    ).toBe(true);
    expect(stopsTransitions('@media (prefers-reduced-motion: reduce) { * { transition-duration: 0s; } }')).toBe(false);
    expect(stopsTransitions('* { transition-duration: 0s !important; }')).toBe(false);
  });
});

describe('every motion in web/src stops under reduced motion (PERF-07)', () => {
  it('finds source files to scan', () => {
    expect(sourceFiles.length).toBeGreaterThan(100);
  });

  it('leaves no animation, smooth scroll or pseudo-element transition running under reduced motion', () => {
    const findings = sourceFiles.flatMap((path) =>
      scanSource(relative(srcDir, path).replaceAll('\\', '/'), readFileSync(path, 'utf8')),
    );
    expect(findings).toEqual([]);
  });

  it('keeps the button pending spinner turning slowly: D-30, the only listed exception', () => {
    const recipe = readFileSync(join(srcDir, SPINNER_FILE), 'utf8');
    expect(recipe).toContain(`'animate-csp-spin ${SPINNER_PARTNER}'`);
  });

  it('stops the two media spinners fully, as built', () => {
    for (const path of ['components/media/media.recipe.ts', 'modules/admin/components/orderPhotos.recipe.ts']) {
      expect(readFileSync(join(srcDir, path), 'utf8'), path).toContain("'animate-csp-spin motion-reduce:animate-none'");
    }
  });

  it('has the base.css rule that sets every transition to 0 s under reduced motion', () => {
    expect(stopsTransitions(readFileSync(join(srcDir, 'ui', 'base.css'), 'utf8'))).toBe(true);
  });

  it('sets no smooth scrolling in a stylesheet', () => {
    for (const name of ['app.css', 'base.css']) {
      expect(readFileSync(join(srcDir, 'ui', name), 'utf8'), name).not.toMatch(/scroll-behavior/);
    }
  });
});
