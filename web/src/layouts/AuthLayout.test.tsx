import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryRouter } from 'react-router';
import { RouterProvider } from 'react-router/dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { expectNoAxeViolations } from '@/test/axe';
import { registerCalls } from '@/test/pwaRegisterStub';
import { allowViewTransitions, forgetViewTransitions } from '@/test/viewTransitionSpy';
import AuthLayout from '@/layouts/AuthLayout';
import { setNavigator } from '@/modules/admin/services/session';
import { appUpdateStore } from '@/modules/admin/hooks/useAppUpdate';

// Keeps the session's own setNavigator and records the function the layout registers, so a test can call it.
vi.mock('@/modules/admin/services/session', async (importOriginal) => {
  const actual = await importOriginal<typeof import('@/modules/admin/services/session')>();
  return { ...actual, setNavigator: vi.fn(actual.setNavigator) };
});

// AuthLayout (App. E.5 frame, plan 04-26; UI-SPEC "AuthLayout"): Blush page root, skip link first, the brand panel with
// no landmark, and one `main#main` around the outlet.

function renderLayout() {
  const router = createMemoryRouter(
    [
      {
        Component: AuthLayout,
        children: [{ path: '/admin/login', element: <p>Inside the card</p> }],
      },
    ],
    { initialEntries: ['/admin/login'] },
  );
  return Object.assign(render(<RouterProvider router={router} />), { router });
}

afterEach(forgetViewTransitions);

describe('AuthLayout (App. E.5)', () => {
  it('changes the page instantly when the session module sends the tab to sign in (14 D-101)', async () => {
    allowViewTransitions();
    const { router } = renderLayout();
    await screen.findByText('Inside the card');
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(undefined);

    vi.mocked(setNavigator).mock.lastCall?.[0]('/admin/login');

    expect(navigate).toHaveBeenCalledWith('/admin/login', expect.not.objectContaining({ viewTransition: true }));
  });

  it('is a Blush page root', async () => {
    const { container } = renderLayout();
    await screen.findByText('Inside the card');

    const root = container.querySelector('[data-theme]');
    expect(root).toHaveAttribute('data-theme', 'light');
  });

  it('has the skip link as the first focusable element, and it lands on the main', async () => {
    const user = userEvent.setup();
    renderLayout();
    await screen.findByText('Inside the card');

    await user.tab();

    const skip = screen.getByRole('link', { name: 'Skip to main content' });
    expect(skip).toHaveFocus();
    await user.keyboard('{Enter}');
    expect(screen.getByRole('main')).toHaveFocus();
  });

  it('has exactly one main (id main, focusable by script) holding the outlet', async () => {
    renderLayout();
    const inside = await screen.findByText('Inside the card');

    const mains = screen.getAllByRole('main');
    expect(mains).toHaveLength(1);
    expect(mains[0]).toHaveAttribute('id', 'main');
    expect(mains[0]).toHaveAttribute('tabindex', '-1');
    expect(mains[0]).toContainElement(inside);
  });

  it('shows the brand panel without a landmark: the logo, the eyebrow, the quote and a hidden numeral', async () => {
    const { container } = renderLayout();
    await screen.findByText('Inside the card');

    expect(screen.getByRole('img', { name: "CSPS: Carmen's Stitch & Printing Services" })).toBeInTheDocument();
    expect(screen.getByText('Staff area')).toBeInTheDocument();
    expect(screen.getByText('Orders, payments and expenses, all in one place.')).toBeInTheDocument();
    const numeral = screen.getByText('C', { selector: 'span[aria-hidden="true"]' });
    expect(numeral).toBeInTheDocument();
    expect(screen.queryByRole('banner')).toBeNull();
    expect(screen.queryByRole('navigation')).toBeNull();
    expect(container.querySelectorAll('main')).toHaveLength(1);
  });

  it('has zero axe violations', async () => {
    const { container } = renderLayout();
    await screen.findByText('Inside the card');

    await expectNoAxeViolations(container);
  });
});

describe('AuthLayout service worker (PERF-06, 14 D-12)', () => {
  // The store is module state and an earlier test may already have registered, so the start call of this render is counted.
  it('starts the staff worker, so the sign-in screens install it too', async () => {
    const start = vi.spyOn(appUpdateStore, 'start');
    renderLayout();
    await screen.findByText('Inside the card');
    await waitFor(() => {
      expect(start).toHaveBeenCalledTimes(1);
    });
    await waitFor(() => {
      expect(registerCalls).toHaveLength(1);
    });
  });
});

describe('AuthLayout update banner (PERF-06, 14 D-33, UI-SPEC W2)', () => {
  it('shows the banner at the top of the page, after the skip link and above the frame, when a version waits', async () => {
    vi.spyOn(appUpdateStore, 'getSnapshot').mockReturnValue({ waiting: true, pending: false });
    const { container } = renderLayout();
    await screen.findByText('Inside the card');

    const banner = screen.getByRole('region', { name: 'A new version is available.' });
    const skip = screen.getByRole('link', { name: 'Skip to main content' });
    const main = screen.getByRole('main');
    expect(skip.compareDocumentPosition(banner) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(banner.compareDocumentPosition(main) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(main).not.toContainElement(banner);
    expect(banner.parentElement?.parentElement).toBe(container.firstElementChild);
    await expectNoAxeViolations(container);
  });

  it('keeps an empty polite region while no version waits', async () => {
    const { container } = renderLayout();
    await screen.findByText('Inside the card');

    expect(container.querySelector('[data-ui="update-banner"]:empty')).not.toBeNull();
    expect(screen.queryByRole('region', { name: 'A new version is available.' })).toBeNull();
  });
});

describe('AuthLayout head tags (PERF-06, 14 D-33)', () => {
  it('adds the staff app tags to the head while it shows, and removes them when it leaves', async () => {
    const { unmount } = renderLayout();
    await screen.findByText('Inside the card');
    expect(document.head.querySelector('link[rel="manifest"]')).not.toBeNull();
    unmount();
    expect(document.head.querySelector('link[rel="manifest"]')).toBeNull();
  });
});
