// @vitest-environment node
// R-33 (14 D-81, D-120): the cut-down brand fonts in src/assets/fonts match their manifest and the pinned @fontsource
// files they were cut from. A changed font package, a changed or stray file, a lost character or a moved glyph fails.
// The files are made by tools/fonts/subset_fonts.py, which also checks outlines at several weights before writing.
import { createHash } from 'node:crypto';
import { readFileSync, readdirSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { readFontMetrics, type FontMetrics } from './font-metrics.mjs';

interface FontFile {
  readonly role: 'latin' | 'latin-ext' | 'vietnamese' | 'peso';
  readonly kind: 'subset' | 'source';
  readonly file?: string;
  readonly source: string;
  readonly sourceSha256: string;
  readonly sourceBytes: number;
  readonly unicodeRange: string;
  readonly sha256?: string;
  readonly bytes?: number;
}

interface Face {
  readonly family: string;
  readonly style: string;
  readonly weight: string;
  readonly display: string;
  readonly format: string;
  readonly package: string;
  readonly version: string;
  readonly stylesheet: string;
  readonly files: readonly FontFile[];
}

interface Manifest {
  readonly ruling: string;
  readonly tool: { readonly fonttools: string; readonly brotli: string; readonly script: string };
  readonly license: string;
  readonly faces: readonly Face[];
}

const fontsDir = new URL('../src/assets/fonts/', import.meta.url);
const nodeModules = new URL('../node_modules/', import.meta.url);
const manifest = JSON.parse(readFileSync(new URL('fonts.json', fontsDir), 'utf8')) as Manifest;
const webPackage = JSON.parse(readFileSync(new URL('../package.json', import.meta.url), 'utf8')) as {
  readonly dependencies: Record<string, string>;
};
const requirements = readFileSync(new URL('../../tools/fonts/requirements.txt', import.meta.url), 'utf8');

const PESO = 0x20b1;
const MINUS = 0x2212;

function sha256(bytes: Uint8Array): string {
  return createHash('sha256').update(bytes).digest('hex');
}

function packageFile(face: Face, path: string): Uint8Array {
  return readFileSync(new URL(`${face.package}/${path}`, nodeModules));
}

function subsetFile(file: FontFile): Uint8Array {
  return readFileSync(new URL(file.file ?? '', fontsDir));
}

/** The code points a CSS unicode-range value covers. */
function codePoints(range: string): Set<number> {
  const points = new Set<number>();
  for (const part of range.split(',')) {
    const [start = '', end = start] = part.trim().replace(/^U\+/i, '').split('-');
    for (let point = parseInt(start, 16); point <= parseInt(end, 16); point += 1) {
      points.add(point);
    }
  }
  return points;
}

/** Every code point the @font-face rules of an @fontsource stylesheet cover. */
function stylesheetCoverage(face: Face): Set<number> {
  const css = new TextDecoder().decode(packageFile(face, face.stylesheet));
  const points = new Set<number>();
  for (const match of css.matchAll(/unicode-range:\s*([^;]+);/g)) {
    for (const point of codePoints(match[1] ?? '')) {
      points.add(point);
    }
  }
  return points;
}

function metrics(bytes: Uint8Array): FontMetrics {
  return readFontMetrics(bytes, ' ');
}

const subsets = manifest.faces.flatMap((face) =>
  face.files.filter((file) => file.kind === 'subset').map((file) => ({ face, file })),
);

describe('fonts.json manifest (R-33, D-120)', () => {
  it('names the approved tool versions, the ruling and the license file', () => {
    expect(manifest.ruling).toBe('D-120');
    expect(manifest.license).toBe('OFL.txt');
    expect(requirements).toContain(`fonttools==${manifest.tool.fonttools}`);
    expect(requirements).toContain(`brotli==${manifest.tool.brotli}`);
    expect(manifest.tool.script).toBe('tools/fonts/subset_fonts.py');
  });

  it('covers the five faces the app uses, Archivo Variable and four Barlow Condensed faces', () => {
    expect(manifest.faces.map((face) => `${face.family} ${face.style} ${face.weight}`)).toEqual([
      'Archivo Variable normal 100 900',
      'Barlow Condensed normal 600',
      'Barlow Condensed normal 700',
      'Barlow Condensed normal 800',
      'Barlow Condensed italic 800',
    ]);
  });

  it.each(manifest.faces)('$family $style $weight: the source version is the one web/package.json pins', (face) => {
    expect(webPackage.dependencies[face.package]).toBe(face.version);
    const installed = JSON.parse(new TextDecoder().decode(packageFile(face, 'package.json'))) as { version: string };
    expect(installed.version).toBe(face.version);
  });

  it.each(manifest.faces)('$family $style $weight: every source file has its recorded hash and size', (face) => {
    for (const file of face.files) {
      const bytes = packageFile(face, file.source);
      expect({ source: file.source, sha256: sha256(bytes), bytes: bytes.byteLength }).toEqual({
        source: file.source,
        sha256: file.sourceSha256,
        bytes: file.sourceBytes,
      });
    }
  });

  it('every subset file has its recorded hash and size, and the folder holds nothing else', () => {
    for (const { file } of subsets) {
      const bytes = subsetFile(file);
      expect({ file: file.file, sha256: sha256(bytes), bytes: bytes.byteLength }).toEqual({
        file: file.file,
        sha256: file.sha256,
        bytes: file.bytes,
      });
    }
    const expected = [...subsets.map(({ file }) => file.file ?? ''), 'OFL.txt', 'fonts.json'].sort();
    expect(readdirSync(fontsDir).sort()).toEqual(expected);
  });

  it('every subset file is smaller than the file it was cut from', () => {
    for (const { file } of subsets) {
      expect(file.bytes ?? Infinity, String(file.file)).toBeLessThan(file.sourceBytes);
    }
  });
});

describe('subset fonts keep every character and width (R-33, D-81)', () => {
  it.each(subsets)(
    '$file.file keeps each character of its range that the source has, at the same width',
    ({ face, file }) => {
      const source = metrics(packageFile(face, file.source));
      const subset = metrics(subsetFile(file));
      const problems: string[] = [];
      for (const point of codePoints(file.unicodeRange)) {
        if (!source.hasCodePoint(point)) {
          continue;
        }
        const label = `U+${point.toString(16).toUpperCase().padStart(4, '0')}`;
        if (!subset.hasCodePoint(point)) {
          problems.push(`${label} is missing`);
        } else if (subset.advanceWidth(point) !== source.advanceWidth(point)) {
          problems.push(
            `${label} width ${String(subset.advanceWidth(point))} != ${String(source.advanceWidth(point))}`,
          );
        }
      }
      expect(problems).toEqual([]);
    },
  );

  it.each(subsets.filter(({ file }) => file.role === 'latin'))(
    '$file.file holds printable ASCII, Latin-1 and the minus sign',
    ({ file }) => {
      const subset = metrics(subsetFile(file));
      const required = [...codePoints('U+0020-007E,U+00A0-00FF'), MINUS];
      expect(required.filter((point) => !subset.hasCodePoint(point))).toEqual([]);
    },
  );

  it('Archivo Variable draws the peso sign from its own small file, and no other file is used for it', () => {
    const archivo = manifest.faces[0];
    const withPeso = archivo?.files.filter((file) => codePoints(file.unicodeRange).has(PESO)) ?? [];
    expect(withPeso.map((file) => [file.role, file.kind, file.unicodeRange])).toEqual([['peso', 'subset', 'U+20B1']]);
    expect(withPeso.map((file) => metrics(subsetFile(file)).hasCodePoint(PESO))).toEqual([true]);
  });

  it('no Barlow Condensed file claims the peso sign, which it has no glyph for (it falls to Archivo)', () => {
    const barlow = manifest.faces.filter((face) => face.family === 'Barlow Condensed');
    expect(barlow.flatMap((face) => face.files).filter((file) => codePoints(file.unicodeRange).has(PESO))).toEqual([]);
  });

  it.each(manifest.faces)('$family $style $weight covers what its @fontsource stylesheet covered', (face) => {
    const covered = new Set(face.files.flatMap((file) => [...codePoints(file.unicodeRange)]));
    const expected = stylesheetCoverage(face);
    if (face.family === 'Barlow Condensed') {
      expected.delete(PESO);
    }
    expect([...covered].sort((a, b) => a - b)).toEqual([...expected].sort((a, b) => a - b));
  });
});

describe('OFL.txt (D-120)', () => {
  it('carries the SIL Open Font License text and both copyright lines', () => {
    const text = readFileSync(new URL('OFL.txt', fontsDir), 'utf8');
    expect(text).toContain('SIL OPEN FONT LICENSE Version 1.1');
    expect(text).toContain('Copyright 2020 The Archivo Project Authors');
    expect(text).toContain('Copyright 2017 The Barlow Project Authors');
  });
});

const srcDir = new URL('../src/', import.meta.url);

/** The descriptors of each @font-face rule in a stylesheet, whitespace collapsed and quotes made double. */
function fontFaces(css: string): Record<string, string>[] {
  return [...css.matchAll(/@font-face\s*\{([^}]*)\}/g)].map((match) => {
    const descriptors: Record<string, string> = {};
    for (const declaration of (match[1] ?? '').split(';')) {
      const colon = declaration.indexOf(':');
      if (colon > 0) {
        const value = declaration
          .slice(colon + 1)
          .replaceAll("'", '"')
          .replace(/\s+/g, ' ')
          .trim();
        descriptors[declaration.slice(0, colon).trim()] = value.replace(/\s*,\s*/g, ',');
      }
    }
    return descriptors;
  });
}

/** The brand @font-face rules base.css must hold: one per manifest file, in manifest order. */
function expectedFaces(): Record<string, string>[] {
  return manifest.faces.flatMap((face) =>
    face.files.map((file) => ({
      'font-family': `"${face.family}"`,
      'font-style': face.style,
      'font-display': face.display,
      'font-weight': face.weight,
      src:
        file.kind === 'subset'
          ? `url("../assets/fonts/${file.file ?? ''}") format("${face.format}")`
          : `url("../../node_modules/${face.package}/${file.source}") format("${face.format}")`,
      'unicode-range': file.unicodeRange,
    })),
  );
}

describe('the app loads the cut-down fonts (R-33, D-81)', () => {
  // D-33 and OR-6: web/src/ui holds only app.css and base.css, and base.css is where @font-face rules live.
  it('app.css, the one stylesheet entry, imports base.css and nothing font-specific', () => {
    const appCss = readFileSync(new URL('ui/app.css', srcDir), 'utf8');
    expect(appCss).toContain('@import "./base.css" layer(base);');
    expect(appCss).not.toMatch(/@font-face|fonts\.css/);
  });

  it('base.css has one brand @font-face per manifest file, with its range, in manifest order', () => {
    const families = new Set(manifest.faces.map((face) => `"${face.family}"`));
    const brandFaces = fontFaces(readFileSync(new URL('ui/base.css', srcDir), 'utf8')).filter((face) =>
      families.has(face['font-family'] ?? ''),
    );
    expect(brandFaces).toEqual(expectedFaces());
  });

  it.each(['App.tsx', 'dev/parity-main.tsx'])('%s no longer imports @fontsource stylesheets', (file) => {
    expect(readFileSync(new URL(file, srcDir), 'utf8')).not.toMatch(/@fontsource/);
  });
});
