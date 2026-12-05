// @vitest-environment node
// 14 D-130: only the public icon drawings ship in the entry chunk, so a staff icon on a public path draws an empty box in
// production. Every icon name written out in code outside the staff module and the dev pages must be a public one, unless
// the file is a shared part only staff screens draw (and no public file imports it).
import { readdirSync, readFileSync } from 'node:fs';
import { basename, join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';

const srcDir = fileURLToPath(new URL('../', import.meta.url));

// Shared parts only staff screens draw. They may name staff icons.
const STAFF_ONLY_PARTS = [
  'components/data/OrderCard.tsx',
  'components/forms/DateInput.tsx',
  'components/lists/ResponsiveTable.tsx',
  'components/lists/SearchBox.tsx',
  'components/media/PhotoTile.tsx',
  'components/money/OrderTotals.tsx',
  'components/navigation/Sidebar.tsx',
  'components/navigation/Topbar.tsx',
  'components/navigation/UserMenu.tsx',
  'components/overlays/ConfirmDialog.tsx',
  'components/states/EmptyValue.tsx',
];

// Not scanned: the staff module, the dev pages, the test harness and the icon tables themselves.
const SKIPPED = /^(modules\/admin\/|dev\/|test\/|components\/brand\/(allIcons|icons)\.ts$)/;
const TEST_FILE = /\.test\.tsx?$/;

// The public side: public pages, the public shell and the route error screens.
const PUBLIC_SIDE = /^(modules\/public\/|layouts\/PublicLayout\.tsx$|core\/routes\/)/;

// <Icon name="x" />, and the icon props of the shared parts (icon, iconRight, confirmIcon, emptyIcon) as a prop, an
// object field or a default value.
const ICON_NAME =
  /<Icon\b[^>]*?\bname=["']([a-z0-9-]+)["']|\b(?:icon|iconRight|confirmIcon|emptyIcon)\s*[=:]\s*\{?\s*["']([a-z0-9-]+)["']/gs;

const filesUnder = (dir: string): string[] =>
  readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const path = join(dir, entry.name);
    return entry.isDirectory() ? filesUnder(path) : [path];
  });

const sourceFiles = (): string[] =>
  filesUnder(srcDir)
    .map((path) => relative(srcDir, path).replaceAll('\\', '/'))
    .filter((name) => /\.tsx?$/.test(name) && !TEST_FILE.test(name));

/** The code without comment lines, so a name in a comment is not a finding. */
function code(name: string): string {
  return readFileSync(join(srcDir, name), 'utf8')
    .split(/\r?\n/)
    .filter((line) => !/^\s*(\/\/|\/\*|\*)/.test(line))
    .join('\n');
}

function iconNames(text: string): string[] {
  return [...text.matchAll(ICON_NAME)].map((match) => match[1] ?? match[2] ?? '');
}

// The PUBLIC_ICONS names, read from icons.ts as text (a node test cannot load it; iconRegistry.test.tsx pins the list).
const publicTable =
  /export const PUBLIC_ICONS = \{(.*?)\n\}/s.exec(
    readFileSync(join(srcDir, 'components/brand/icons.ts'), 'utf8'),
  )?.[1] ?? '';
const PUBLIC_NAMES = new Set([...publicTable.matchAll(/^\s*'?([a-z0-9-]+)'?:/gm)].map((match) => match[1] ?? ''));

const isPublic = (icon: string): boolean => PUBLIC_NAMES.has(icon);

describe('icons outside the staff module are public ones (14 D-130)', () => {
  it('reads the public names from icons.ts', () => {
    expect(PUBLIC_NAMES.size).toBeGreaterThan(20);
    expect(PUBLIC_NAMES).toContain('phone');
    expect(PUBLIC_NAMES).toContain('triangle-alert');
    expect(PUBLIC_NAMES).not.toContain('archive');
  });

  it('reads every way the code names an icon', () => {
    const sample = [
      '<Icon name="phone" size={18} />',
      '<Icon\n  size={18}\n  name="archive"\n/>',
      '<Button icon="plus">Add</Button>',
      "<Button icon={'search'} />",
      "{ icon: 'wallet', label: 'Money' }",
      "function EmptyState({ icon = 'inbox' }) {}",
      '<Dialog confirmIcon="trash-2" emptyIcon="receipt" iconRight="arrow-right" />',
      '<input name="email" />',
    ].join('\n');

    expect(iconNames(sample)).toEqual([
      'phone',
      'archive',
      'plus',
      'search',
      'wallet',
      'inbox',
      'trash-2',
      'receipt',
      'arrow-right',
    ]);
  });

  it('finds no staff icon in any file outside the staff module, the dev pages and the staff-only shared parts', () => {
    const hits = sourceFiles()
      .filter((name) => !SKIPPED.test(name) && !STAFF_ONLY_PARTS.includes(name))
      .flatMap((name) =>
        iconNames(code(name))
          .filter((icon) => !isPublic(icon))
          .map((icon) => `${name}: ${icon}`),
      );

    expect(hits).toEqual([]);
  });

  it('keeps the staff-only list true: each part exists, names a staff icon and no public file imports it', () => {
    const files = sourceFiles();
    const publicImports = files
      .filter((name) => PUBLIC_SIDE.test(name))
      .flatMap((name) => [...code(name).matchAll(/import\s+(?:type\s+)?\{([^}]*)\}\s+from/g)])
      .flatMap((match) => (match[1] ?? '').split(',').map((part) => part.trim().replace(/^type\s+/, '')));

    for (const part of STAFF_ONLY_PARTS) {
      expect(files, part).toContain(part);
      expect(
        iconNames(code(part)).some((icon) => !isPublic(icon)),
        part,
      ).toBe(true);
      expect(publicImports, part).not.toContain(basename(part, '.tsx'));
    }
  });
});
