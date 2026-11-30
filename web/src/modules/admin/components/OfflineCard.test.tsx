// SPEC-GAP: OfflineCard
// The W3 offline card and screen (14 D-15, D-31 to D-33; UI-SPEC W3 loading and error): focus on the h1, Try Again goes
// pending and checks again, a failed retry keeps focus on the button and is read politely, and nothing retries by itself.
import { act, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryRouter } from 'react-router';
import { RouterProvider } from 'react-router/dom';
import { describe, expect, it, vi } from 'vitest';
import { expectNoAxeViolations } from '@/test/axe';
import { OfflineBootError } from '@/modules/admin/offlineBoot';
import { AdminBootErrorBoundary, OfflineCard } from './OfflineCard';

const STILL_OFFLINE = 'Still no signal. Check your mobile data or Wi-Fi, then try again.';

describe('OfflineCard', () => {
  it('at rest: the h1 takes focus, Try Again waits, and the status line is empty', async () => {
    const { container } = render(<OfflineCard />);

    const heading = screen.getByRole('heading', { level: 1, name: "You're offline" });
    expect(heading).toHaveFocus();
    expect(screen.getByRole('button', { name: 'Try Again' })).not.toHaveAttribute('aria-busy');
    expect(screen.getByRole('status')).toHaveTextContent('');
    await expectNoAxeViolations(container);
  });

  it('pending: the button reads "Checking", is busy and the status line stays empty', async () => {
    const { container } = render(<OfflineCard pending />);

    const button = screen.getByRole('button', { name: 'Checking' });
    expect(button).toHaveAttribute('aria-busy', 'true');
    expect(screen.getByRole('status')).toHaveTextContent('');
    await expectNoAxeViolations(container);
  });

  it('after a failed retry: Try Again again, and the status line says there is still no signal', async () => {
    const { container } = render(<OfflineCard failed />);

    expect(screen.getByRole('button', { name: 'Try Again' })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent(STILL_OFFLINE);
    expect(screen.queryByRole('alert')).toBeNull();
    await expectNoAxeViolations(container);
  });

  it('a press calls onTryAgain, and a press while pending does nothing', async () => {
    const onTryAgain = vi.fn();
    const user = userEvent.setup();
    const { rerender } = render(<OfflineCard onTryAgain={onTryAgain} />);

    await user.click(screen.getByRole('button', { name: 'Try Again' }));
    expect(onTryAgain).toHaveBeenCalledTimes(1);

    rerender(<OfflineCard onTryAgain={onTryAgain} pending />);
    await user.click(screen.getByRole('button', { name: 'Checking' }));
    expect(onTryAgain).toHaveBeenCalledTimes(1);
  });

  it('leaves focus alone when told to (the showcase demos)', () => {
    render(<OfflineCard focusHeading={false} />);

    expect(screen.getByRole('heading', { level: 1, name: "You're offline" })).not.toHaveFocus();
  });
});

describe('the offline screen with Try Again', () => {
  /** One route whose loader reads the signal: no signal throws the offline boot error, as the admin loaders do. */
  function setup() {
    const signal = { online: false };
    const loader = vi.fn((): Promise<null> | null => {
      if (!signal.online) {
        throw new OfflineBootError();
      }
      return null;
    });
    const router = createMemoryRouter(
      [
        {
          path: '/admin/login',
          ErrorBoundary: AdminBootErrorBoundary,
          HydrateFallback: () => null,
          loader,
          Component: () => <h1>Sign in</h1>,
        },
      ],
      { initialEntries: ['/admin/login'] },
    );
    render(<RouterProvider router={router} />);
    return { signal, loader, router };
  }

  it('Try Again goes pending and checks again; still offline, the button keeps focus and the status line is read', async () => {
    let release: (() => void) | undefined;
    const { loader } = setup();
    const user = userEvent.setup();
    await screen.findByRole('heading', { level: 1, name: "You're offline" });
    loader.mockImplementationOnce(() => {
      throw new OfflineBootError();
    });
    // Holds the next check open, so the pending state can be seen.
    loader.mockImplementationOnce(
      () =>
        new Promise<never>((_resolve, reject) => {
          release = () => {
            reject(new OfflineBootError());
          };
        }),
    );

    await user.click(screen.getByRole('button', { name: 'Try Again' }));

    await waitFor(() => {
      expect(screen.getByRole('status')).toHaveTextContent(STILL_OFFLINE);
    });
    const button = screen.getByRole('button', { name: 'Try Again' });
    expect(button).toHaveFocus();
    expect(screen.getAllByRole('status')).toHaveLength(1);
    expect(loader).toHaveBeenCalledTimes(2);

    // A second press clears the line while it checks, so the next failure is read again.
    await user.click(button);
    expect(await screen.findByRole('button', { name: 'Checking' })).toHaveFocus();
    expect(screen.getByRole('status')).toHaveTextContent('');
    await act(async () => {
      release?.();
      await Promise.resolve();
    });
    await waitFor(() => {
      expect(screen.getByRole('status')).toHaveTextContent(STILL_OFFLINE);
    });
    expect(screen.getByRole('button', { name: 'Try Again' })).toHaveFocus();
    await expectNoAxeViolations(document.body);
  });

  it('a check that fails with the same error object still ends, so Checking never sticks (WR-03)', async () => {
    const { loader } = setup();
    const user = userEvent.setup();
    await screen.findByRole('heading', { level: 1, name: "You're offline" });
    const cached = new OfflineBootError();
    loader.mockImplementation(() => {
      throw cached;
    });

    for (const calls of [2, 3]) {
      await user.click(screen.getByRole('button', { name: 'Try Again' }));
      await waitFor(() => {
        expect(screen.getByRole('status')).toHaveTextContent(STILL_OFFLINE);
      });
      const button = screen.getByRole('button', { name: 'Try Again' });
      expect(button).not.toHaveAttribute('aria-busy');
      expect(button).toHaveFocus();
      expect(loader).toHaveBeenCalledTimes(calls);
    }
  });

  it('a double press checks once (WR-03)', async () => {
    const { loader } = setup();
    await screen.findByRole('heading', { level: 1, name: "You're offline" });
    const button = screen.getByRole('button', { name: 'Try Again' });

    await act(async () => {
      button.click();
      button.click();
      await Promise.resolve();
    });

    await waitFor(() => {
      expect(screen.getByRole('status')).toHaveTextContent(STILL_OFFLINE);
    });
    expect(loader).toHaveBeenCalledTimes(2);
  });

  it('with the signal back, Try Again opens the asked route', async () => {
    const { signal, router } = setup();
    const user = userEvent.setup();
    await screen.findByRole('heading', { level: 1, name: "You're offline" });

    signal.online = true;
    await user.click(screen.getByRole('button', { name: 'Try Again' }));

    expect(await screen.findByRole('heading', { level: 1, name: 'Sign in' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: "You're offline" })).toBeNull();
    expect(router.state.location.pathname).toBe('/admin/login');
  });

  it('never checks again by itself, not even when the browser says it is back online (14 D-33)', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    try {
      const { signal, loader } = setup();
      await screen.findByRole('heading', { level: 1, name: "You're offline" });
      // The screen's effects have run (the title is set in one), so a listener would be in place by now.
      await waitFor(() => {
        expect(document.title).toBe("You're offline · CSPS Admin");
      });

      signal.online = true;
      // Lets every timer, microtask and router update that an event could start run to the end before the check.
      await act(async () => {
        window.dispatchEvent(new Event('online'));
        document.dispatchEvent(new Event('visibilitychange'));
        await vi.advanceTimersByTimeAsync(30 * 60_000);
      });
      await act(async () => {
        await vi.advanceTimersByTimeAsync(1_000);
      });

      expect(loader).toHaveBeenCalledTimes(1);
      expect(screen.getByRole('heading', { level: 1, name: "You're offline" })).toBeInTheDocument();
      expect(screen.queryByRole('heading', { name: 'Sign in' })).toBeNull();
    } finally {
      vi.useRealTimers();
    }
  });

  it('another failure at boot shows the admin error screen, not the offline screen', async () => {
    const router = createMemoryRouter(
      [
        {
          path: '/admin',
          ErrorBoundary: AdminBootErrorBoundary,
          HydrateFallback: () => null,
          loader: () => {
            throw new Error('server is down');
          },
          Component: () => null,
        },
      ],
      { initialEntries: ['/admin'] },
    );
    render(<RouterProvider router={router} />);

    expect(await screen.findByText('Something went wrong')).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: "You're offline" })).toBeNull();
  });
});
