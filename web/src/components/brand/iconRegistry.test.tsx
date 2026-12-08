// 14 D-130: public drawings ship in the entry; the rest load with the staff side (registerAllIcons in the admin routes).
import { render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ICONS, registerAllIcons } from './allIcons';
import { Icon } from './Icon';
import { clearRegisteredIcons, findIcon, PUBLIC_ICONS } from './icons';

// Every icon a public page, the public shell or a shared part they use draws (plan 14-42 scan of the public chunks).
const PUBLIC_NAMES = [
  'arrow-right',
  'arrow-up-right',
  'camera',
  'chevron-down',
  'chevron-left',
  'chevron-right',
  'circle-check',
  'clipboard-list',
  'clock',
  'cloud-upload',
  'image',
  'info',
  'layout-grid',
  'loader-circle',
  'lock',
  'map-pin',
  'menu',
  'message-circle',
  'palette',
  'phone',
  'printer',
  'ruler',
  'scissors',
  'shield-check',
  'shirt',
  'star',
  'triangle-alert',
  'truck',
  'users',
  'x',
  'zap',
];

afterEach(() => {
  vi.unstubAllEnvs();
  registerAllIcons();
});

describe('the public icon set (14 D-130)', () => {
  it('holds exactly the icons public pages draw, each the same drawing as the full set', () => {
    expect(Object.keys(PUBLIC_ICONS).sort()).toEqual(PUBLIC_NAMES);
    for (const name of PUBLIC_NAMES) {
      expect(PUBLIC_ICONS[name as keyof typeof PUBLIC_ICONS]).toBe(ICONS[name as keyof typeof ICONS]);
    }
  });

  it('draws a public icon without the staff set', () => {
    clearRegisteredIcons();
    const { container } = render(<Icon name="phone" />);
    expect(container.querySelector('svg.lucide-phone')).not.toBeNull();
  });

  it('draws a staff icon once the full set is registered', () => {
    clearRegisteredIcons();
    registerAllIcons();
    const { container } = render(<Icon name="archive" />);
    expect(container.querySelector('svg.lucide-archive')).not.toBeNull();
  });

  it('throws outside production when a staff icon is asked for before the staff set loads', () => {
    clearRegisteredIcons();
    expect(() => findIcon('archive')).toThrow('Icon "archive" is staff-only');
  });

  it('draws an empty box of the same size in production when a staff icon is missing', () => {
    clearRegisteredIcons();
    vi.stubEnv('PROD', true);
    expect(findIcon('archive')).toBeUndefined();
    const { container } = render(<Icon name="archive" size={18} />);
    const svg = container.querySelector('svg');
    expect(svg).not.toBeNull();
    expect(svg).toHaveAttribute('width', '18');
    expect(svg).toHaveAttribute('height', '18');
    expect(svg).toHaveAttribute('aria-hidden', 'true');
    expect(svg?.childElementCount).toBe(0);
  });

  it('keeps the label on the empty box in production, so a control the icon names keeps its name', () => {
    clearRegisteredIcons();
    vi.stubEnv('PROD', true);
    const { container } = render(<Icon name="archive" label="Archive" />);
    const svg = container.querySelector('svg');
    expect(svg).toHaveAttribute('role', 'img');
    expect(svg).toHaveAttribute('aria-label', 'Archive');
    expect(svg).not.toHaveAttribute('aria-hidden');
    expect(svg?.childElementCount).toBe(0);
  });
});
