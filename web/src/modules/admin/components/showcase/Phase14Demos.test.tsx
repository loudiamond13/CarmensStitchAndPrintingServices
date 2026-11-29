// SPEC-GAP: UpdateBanner
// Phase 14 demos in the Component Showcase (UI-SPEC Visual Review "Component Showcase additions"; plan 14-23): the W2
// update banner shown and pending, in Blush and Espresso, and at a phone's width. Each demo has its own demo store, so
// nothing registers a worker, sends a request or reloads the page.
import { render, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import axe from 'axe-core';
import { afterEach, beforeEach, describe, expect, it, vi, type MockInstance } from 'vitest';
import { expectNoAxeViolations } from '@/test/axe';
import { registerCalls, resetRegisterStub, updateCalls } from '@/test/pwaRegisterStub';
import { EXTRA_CASES } from './ShowcaseDemos';
import { Phase14Demos } from './Phase14Demos';

function caseFrame(id: string): HTMLElement {
  const frame = document.querySelector(`[data-case="${id}"]`);
  if (!(frame instanceof HTMLElement)) {
    throw new Error(`No [data-case="${id}"] frame.`);
  }
  return frame;
}

const CASES = [
  ['update-banner-blush', 'light', 'Reload', 'Blush demo'],
  ['update-banner-espresso', 'dark', 'Reload', 'Espresso demo'],
  ['update-banner-pending-blush', 'light', 'Reloading', 'Pending Blush demo'],
  ['update-banner-pending-espresso', 'dark', 'Reloading', 'Pending Espresso demo'],
  ['update-banner-320', 'light', 'Reload', '320px demo'],
] as const;

let fetchSpy: MockInstance<typeof fetch>;

beforeEach(() => {
  resetRegisterStub();
  fetchSpy = vi.spyOn(globalThis, 'fetch');
});

afterEach(() => {
  fetchSpy.mockRestore();
});

describe('Phase14Demos', () => {
  it('draws the five cases in order', () => {
    render(<Phase14Demos />);

    const ids = [...document.querySelectorAll('[data-case]')].map((frame) => frame.getAttribute('data-case'));
    expect(ids).toEqual(CASES.map(([id]) => id));
  });

  it.each(CASES)('%s shows the banner in the %s theme with "%s"', (id, theme, label, name) => {
    render(<Phase14Demos />);
    const frame = caseFrame(id);

    expect(frame.querySelector(`[data-theme="${theme}"]`)).not.toBeNull();
    const banner = within(frame).getByRole('region', { name: `A new version is available. ${name}` });
    expect(within(banner).getByText('A new version is available.')).toBeInTheDocument();
    expect(within(banner).getByText('Save your work first, then reload.')).toBeInTheDocument();
    expect(within(banner).getByRole('button', { name: label })).toBeInTheDocument();
  });

  it('shows the pending button as busy', () => {
    render(<Phase14Demos />);

    const button = within(caseFrame('update-banner-pending-blush')).getByRole('button', { name: 'Reloading' });
    expect(button).toHaveAttribute('aria-busy', 'true');
  });

  it('goes pending on a press, and never registers a worker, sends a request or asks a worker to take over', async () => {
    render(<Phase14Demos />);
    const user = userEvent.setup();

    await user.click(within(caseFrame('update-banner-blush')).getByRole('button', { name: 'Reload' }));

    expect(within(caseFrame('update-banner-blush')).getByRole('button', { name: 'Reloading' })).toBeInTheDocument();
    expect(within(caseFrame('update-banner-espresso')).getByRole('button', { name: 'Reload' })).toBeInTheDocument();
    expect(registerCalls).toHaveLength(0);
    expect(updateCalls.count).toBe(0);
    expect(fetchSpy).not.toHaveBeenCalled();
  });

  it('has zero axe violations', async () => {
    const { container } = render(<Phase14Demos />);

    await expectNoAxeViolations(container);
  });

  it('names every banner region differently, so axe landmark-unique passes (IN-04)', async () => {
    const { container } = render(<Phase14Demos />);

    const results = await axe.run(container, { runOnly: { type: 'rule', values: ['landmark-unique'] } });
    expect(results.violations.map((violation) => violation.id)).toEqual([]);
    expect(results.passes.map((pass) => pass.id)).toEqual(['landmark-unique']);
  });

  it('is listed at the end of the Feedback section', () => {
    expect(EXTRA_CASES.feedback?.at(-1)).toEqual({ id: 'showcase-update-banner', Component: Phase14Demos, demo: true });
  });
});
