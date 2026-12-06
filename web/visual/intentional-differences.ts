// The registry of everything the look-equality proof is allowed to treat as different (WEB-02, D-33, UI-SPEC
// "Intentional differences"). Look rulings (D-01, D-02, D-03, D-05, D-31, D-41, WEB-09, PERF-05) are NOT here: they sit in
// the reference's rulings layer (visual/reference/rulings.css), so the two sides render equal. This file holds only
// what cannot be made equal by CSS:
//   - STRUCTURAL_EXCEPTIONS: an element whose tag differs on purpose (paired by scenario id and DOM path), an element
//     only the implementation has on purpose (set aside on that side before the comparison, D-50), and the icon
//     drawings, which are masked while the icon wrapper is still compared;
//   - TOLERANCE_OVERRIDES: a per-scenario pixel tolerance. It is empty, and an entry needs an owner decision and a
//     reason the owner can read (threat T-02-39: drift must never hide behind a tolerance).
// Every entry carries a decision ID; assertRegistry() (run by the parity suite at load and by compare.test.ts) rejects
// an entry without one.

/** An element the implementation renders with another tag on purpose; styles, box and pixels must still be equal. */
export interface ElementException {
  readonly kind: 'element';
  /** The scenario id (the `[data-case]` value). */
  readonly scenario: string;
  /** The child-index path from the case root, as compare.ts records it (`0` is the root, `0/2/1` its third child's second child). */
  readonly path: string;
  /** The tag the approved design renders there. */
  readonly reference: string;
  /** The tag the implementation renders there. */
  readonly impl: string;
  readonly decision: string;
  readonly reason: string;
}

/**
 * An element only the implementation renders, on purpose. The parity suite checks it is at `path` with `tag`, then sets it
 * aside (hidden, and left out of the record with its later siblings renumbered), so the rest of the case is still
 * compared exactly. A missing element or another tag fails the case.
 */
export interface InsertedElementException {
  readonly kind: 'inserted-element';
  readonly scenario: string;
  /** The implementation's child-index path from the case root; never the root itself. */
  readonly path: string;
  readonly tag: string;
  readonly decision: string;
  readonly reason: string;
}

/**
 * Icon drawings: an `<svg>` with this viewBox AND its side's icon class is compared as a wrapper only, and masked in
 * screenshots. Any other svg, whatever its viewBox, is compared in full (TOOL-WR-05).
 */
export interface DrawingMask {
  readonly kind: 'icon-drawing';
  readonly viewBox: string;
  /** The class the reference icon wrapper carries (App. D.3 `Icon`). */
  readonly referenceClass: string;
  /** The class the implementation icon wrapper carries (lucide-react). */
  readonly implClass: string;
  readonly decision: string;
  readonly reason: string;
}

/** How one side marks its icon wrappers. */
export interface IconMarker {
  readonly viewBox: string;
  readonly className: string;
}

export type StructuralException = ElementException | InsertedElementException | DrawingMask;

/** A per-scenario pixel tolerance. Needs an owner decision and a reason the owner can read. */
export interface ToleranceOverride {
  readonly scenario: string;
  readonly maxDiffPixels: number;
  readonly decision: string;
  readonly reason: string;
}

const LOGOUT_REASON =
  'The Sidebar Logout is a <button type="button"> instead of the approved <a href="#">, with the same look ' +
  '(owner-confirmed, D-31). Each path was confirmed by plan 02-26 against its sidebar scenario: the tag is the only ' +
  'difference there, and the styles, box and pixels are equal.';

export const STRUCTURAL_EXCEPTIONS: readonly StructuralException[] = Object.freeze([
  // D-27: [data-case] > aside > .csp-sidebar-foot > Logout. The foot holds the user chip first when it is shown
  // (expanded, with a user), so Logout is its second child there and its first child on the collapsed sidebar. The
  // scenarios are in src/dev/scenarios/groups/navigation.ts (plan 02-26, paths confirmed by the parity run).
  {
    kind: 'element',
    scenario: 'sidebar-dashboard-current',
    path: '0/0/2/1',
    reference: 'a',
    impl: 'button',
    decision: 'D-27',
    reason: LOGOUT_REASON,
  },
  {
    kind: 'element',
    scenario: 'sidebar-users-current',
    path: '0/0/2/1',
    reference: 'a',
    impl: 'button',
    decision: 'D-27',
    reason: LOGOUT_REASON,
  },
  {
    kind: 'element',
    scenario: 'sidebar-collapsed',
    path: '0/0/2/0',
    reference: 'a',
    impl: 'button',
    decision: 'D-27',
    reason: LOGOUT_REASON,
  },
  // D-27 in the admin shell (plan 02-31, src/dev/scenarios/groups/layouts-admin.ts): case > .s-admin > side column >
  // aside > foot > Logout, with the user chip before it; the boundary cases hold the frame in one more page root.
  ...['admin-shell-dashboard', 'admin-shell-dashboard-dark', 'admin-shell-users', 'admin-shell-users-dark'].map(
    (scenario) =>
      ({
        kind: 'element',
        scenario,
        path: '0/0/0/0/2/1',
        reference: 'a',
        impl: 'button',
        decision: 'D-27',
        reason: LOGOUT_REASON,
      }) as const,
  ),
  ...['admin-shell-767-5', 'admin-shell-767-5-dark', 'admin-shell-1023-5', 'admin-shell-1023-5-dark'].map(
    (scenario) =>
      ({
        kind: 'element',
        scenario,
        path: '0/0/0/0/0/2/1',
        reference: 'a',
        impl: 'button',
        decision: 'D-27',
        reason: LOGOUT_REASON,
      }) as const,
  ),
  // D-41 R2-17 (owner, 2026-10-13): the public footer column titles Shop, Visit and Contact are h2 where App. E.1 has
  // h4 (src/dev/scenarios/groups/layouts-public.ts, public-shell): case > footer > container > grid > column > title.
  // Paths read from the parity report (`--grep @layouts-public`), where the tag is the only difference.
  ...['0/2/0/0/1/0', '0/2/0/0/2/0', '0/2/0/0/3/0'].map(
    (path) =>
      ({
        kind: 'element',
        scenario: 'public-shell',
        path,
        reference: 'h4',
        impl: 'h2',
        decision: 'D-41',
        reason:
          "The public footer column titles are h2 instead of the approved h4 (owner, D-41 R2-17), so the page's " +
          'headings go h1 → h2. The look comes from the classes, so styles, box and pixels are equal.',
      }) as const,
  ),
  // D-50 (owner, 2026-11-28): the footer Legal row (LEGAL-05, Phase 12) is not in App. E.1 or E.4. Full footer: case >
  // footer > container > bottom block > nav. One-row footer: case > footer > container > nav, after the row.
  ...(
    [
      ['public-shell', '0/2/0/1/0'],
      ['public-shell-base', '0/2/0/1'],
    ] as const
  ).map(
    ([scenario, path]) =>
      ({
        kind: 'inserted-element',
        scenario,
        path,
        tag: 'nav',
        decision: 'D-50',
        reason:
          'The approved footer has no Legal row; Phase 12 added it on purpose (LEGAL-05). It is set aside on the ' +
          'implementation side only, and the rest of the footer must still match exactly.',
      }) as const,
  ),
  // D-32: the approved design draws its icons from App. D.5 node data; the app uses lucide-react 1.53.0 (D-34), whose
  // drawings the owner approved separately. Both render a 24 x 24 viewBox wrapper: App. D.3 `Icon` with class
  // csp-icon, lucide-react with class lucide (src/components/brand/Icon.test.tsx pins it).
  {
    kind: 'icon-drawing',
    viewBox: '0 0 24 24',
    referenceClass: 'csp-icon',
    implClass: 'lucide',
    decision: 'D-32',
    reason:
      'Icon drawings come from lucide-react 1.53.0 (20 of 56 redrawn, approved by the owner); the wrapper size, ' +
      'colour, stroke, display and alignment are still compared, and the drawing is masked in screenshots.',
  },
] satisfies readonly StructuralException[]);

/** Empty on purpose: every case must be pixel-identical. An entry needs an owner decision (D-08) and a reason. */
export const TOLERANCE_OVERRIDES: readonly ToleranceOverride[] = Object.freeze([]);

/** A class name the mask selector can use as is (`svg.<class>`). */
const PLAIN_CLASS = /^[A-Za-z][A-Za-z0-9_-]*$/;

/** A child-index path below the case root: `0/2`, `0/2/0/1`. */
const CHILD_PATH = /^0(?:\/\d+)+$/;

/** A decision ID as the planning documents write them: D-27, D-31, D-BL-02, O-6, WEB-09, PERF-05, A11Y-04. */
const DECISION_ID = /^(?:D-(?:BL-)?\d+|O-\d+|[A-Z][A-Z0-9]*-\d+)$/;

/**
 * Throws a plain Error naming the first entry that has no decision ID, no reason, a duplicate key, a negative or
 * non-integer pixel count, equal tags (element exceptions), or no tag or a path that is not below the case root
 * (inserted elements). The parity suite runs it at load.
 */
export function assertRegistry(
  structural: readonly StructuralException[] = STRUCTURAL_EXCEPTIONS,
  tolerances: readonly ToleranceOverride[] = TOLERANCE_OVERRIDES,
): void {
  const seen = new Set<string>();
  const check = (key: string, decision: string, reason: string): void => {
    if (!DECISION_ID.test(decision)) {
      throw new Error(`Intentional difference ${key} needs an owner decision ID (got "${decision}").`);
    }
    if (reason.trim() === '') {
      throw new Error(`Intentional difference ${key} needs a reason the owner can read.`);
    }
    if (seen.has(key)) {
      throw new Error(`Intentional difference ${key} is listed more than once.`);
    }
    seen.add(key);
  };
  for (const entry of structural) {
    if (entry.kind === 'element') {
      if (entry.reference === entry.impl) {
        throw new Error(`Element exception ${entry.scenario} ${entry.path} lists the same tag on both sides.`);
      }
      check(`element ${entry.scenario} ${entry.path}`, entry.decision, entry.reason);
    } else if (entry.kind === 'inserted-element') {
      if (entry.tag.trim() === '') {
        throw new Error(`Inserted element ${entry.scenario} ${entry.path} needs the tag the implementation renders.`);
      }
      if (!CHILD_PATH.test(entry.path)) {
        throw new Error(`Inserted element ${entry.scenario} needs a child-index path below the case root.`);
      }
      check(`inserted ${entry.scenario} ${entry.path}`, entry.decision, entry.reason);
    } else {
      if (!PLAIN_CLASS.test(entry.referenceClass) || !PLAIN_CLASS.test(entry.implClass)) {
        throw new Error(`Icon-drawing mask ${entry.viewBox} needs a plain class name for each side.`);
      }
      check(`icon-drawing ${entry.viewBox}`, entry.decision, entry.reason);
    }
  }
  for (const entry of tolerances) {
    if (!Number.isInteger(entry.maxDiffPixels) || entry.maxDiffPixels < 0) {
      throw new Error(`Tolerance override ${entry.scenario} needs a whole, non-negative pixel count.`);
    }
    check(`tolerance ${entry.scenario}`, entry.decision, entry.reason);
  }
}

/** The element exceptions of one scenario. */
export function elementExceptionsFor(
  scenario: string,
  structural: readonly StructuralException[] = STRUCTURAL_EXCEPTIONS,
): ElementException[] {
  return structural.filter(
    (entry): entry is ElementException => entry.kind === 'element' && entry.scenario === scenario,
  );
}

/** The inserted elements of one scenario (D-50). */
export function insertedElementsFor(
  scenario: string,
  structural: readonly StructuralException[] = STRUCTURAL_EXCEPTIONS,
): InsertedElementException[] {
  return structural.filter(
    (entry): entry is InsertedElementException => entry.kind === 'inserted-element' && entry.scenario === scenario,
  );
}

/** How `side` marks the icon wrappers whose drawing is masked (D-32), or null when the registry masks no drawing. */
export function maskedIcon(
  side: 'reference' | 'impl',
  structural: readonly StructuralException[] = STRUCTURAL_EXCEPTIONS,
): IconMarker | null {
  const mask = structural.find((entry): entry is DrawingMask => entry.kind === 'icon-drawing');
  if (mask === undefined) {
    return null;
  }
  return { viewBox: mask.viewBox, className: side === 'reference' ? mask.referenceClass : mask.implClass };
}

/** The CSS selector of the icon wrappers a screenshot masks on one side. */
export function iconSelector(marker: IconMarker): string {
  return `svg.${marker.className}[viewBox=${JSON.stringify(marker.viewBox)}]`;
}

/** The pixel tolerance for one scenario: 0 unless an override with an owner decision says otherwise. */
export function maxDiffPixelsFor(
  scenario: string,
  tolerances: readonly ToleranceOverride[] = TOLERANCE_OVERRIDES,
): number {
  return tolerances.find((entry) => entry.scenario === scenario)?.maxDiffPixels ?? 0;
}
