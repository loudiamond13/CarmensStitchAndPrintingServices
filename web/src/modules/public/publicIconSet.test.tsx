// 14 D-130: tests under modules/public draw with the public icon set only (test/setup.ts). If the setup stopped telling a
// public test apart, every public test would draw staff icons and still pass; this test fails instead.
import { describe, expect, it } from 'vitest';
import { findIcon } from '@/components/brand/icons';

describe('a public test has the public icon set only (14 D-130)', () => {
  it('throws for a staff-only icon', () => {
    expect(() => findIcon('archive')).toThrow('staff-only');
  });

  it('draws a public icon', () => {
    expect(findIcon('phone')).toBeDefined();
  });
});
