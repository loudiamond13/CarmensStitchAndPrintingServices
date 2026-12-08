// 14 D-130: the /dev showcase draws staff icons, so its route table registers the full set when it loads.
import { afterEach, describe, expect, it, vi } from 'vitest';

afterEach(() => {
  vi.resetModules();
});

describe('the dev route table (14 D-130)', () => {
  it('registers the staff icons when it loads, so /dev screens draw them', async () => {
    vi.resetModules();
    const { findIcon } = await import('@/components/brand/icons');
    expect(() => findIcon('calendar')).toThrow('staff-only');

    await import('@/modules/admin/devRoutes');

    expect(findIcon('calendar')).toBeDefined();
  });
});
