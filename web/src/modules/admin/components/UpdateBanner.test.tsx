// SPEC-GAP: UpdateBanner
// The W2 update banner (PERF-06; 14 D-14, D-27, D-33; UI-SPEC W2): an always-mounted polite region that holds the strip
// while a new version waits, never takes focus, and reloads only this tab when Reload is pressed.
import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { expectNoAxeViolations } from '@/test/axe';
import { registerCalls, resetRegisterStub, updateCalls } from '@/test/pwaRegisterStub';
import { createAppUpdateStore, type AppUpdateStore } from '@/modules/admin/hooks/useAppUpdate';
import { UpdateBanner } from './UpdateBanner';

/** A started store with a fake page reload and a registration that has a worker waiting. */
async function startedStore() {
  const reloadPage = vi.fn();
  const store = createAppUpdateStore({ reloadPage });
  store.start();
  await waitFor(() => {
    expect(registerCalls).toHaveLength(1);
  });
  const options = registerCalls[0];
  const registration = {
    update: () => Promise.resolve(),
    waiting: {} as ServiceWorker,
  } as unknown as ServiceWorkerRegistration;
  options?.onRegisteredSW?.('/sw.js', registration);
  return { store, reloadPage, options };
}

function renderBanner(store: AppUpdateStore, theme: 'light' | 'dark' = 'light') {
  return render(
    <div data-theme={theme}>
      <label>
        Customer name
        <input />
      </label>
      <UpdateBanner store={store} />
    </div>,
  );
}

function liveRegion(container: HTMLElement): HTMLElement {
  const region = container.querySelector('[aria-live="polite"]');
  if (!(region instanceof HTMLElement)) {
    throw new Error('No polite live region.');
  }
  return region;
}

beforeEach(() => {
  resetRegisterStub();
});

afterEach(() => {
  vi.useRealTimers();
});

describe('UpdateBanner with no update (UI-SPEC W2 empty)', () => {
  it('keeps an empty polite region mounted, with no role and no section', async () => {
    const { store } = await startedStore();
    const { container } = renderBanner(store);

    const region = liveRegion(container);
    expect(region).toBeEmptyDOMElement();
    expect(region).not.toHaveAttribute('role');
    expect(screen.queryByRole('region')).toBeNull();
  });
});

describe('UpdateBanner when a new version waits (UI-SPEC W2 populated)', () => {
  it('shows the message, the save hint and Reload inside the polite region, and leaves focus where it was', async () => {
    const { store, options } = await startedStore();
    const { container } = renderBanner(store);
    const input = screen.getByRole('textbox', { name: 'Customer name' });
    input.focus();

    act(() => {
      options?.onNeedRefresh?.();
    });

    const section = screen.getByRole('region', { name: 'A new version is available.' });
    expect(liveRegion(container)).toContainElement(section);
    expect(section.tagName).toBe('SECTION');
    expect(within(section).getByText('Save your work first, then reload.')).toBeInTheDocument();
    expect(within(section).getByRole('button', { name: 'Reload' })).toBeInTheDocument();
    expect(within(section).queryByRole('button', { name: /close|dismiss/i })).toBeNull();
    expect(input).toHaveFocus();
  });

  it('shows one banner however many versions arrive', async () => {
    const { store, options } = await startedStore();
    renderBanner(store);

    act(() => {
      options?.onNeedRefresh?.();
      options?.onNeedRefresh?.();
    });

    expect(screen.getAllByRole('region', { name: 'A new version is available.' })).toHaveLength(1);
  });
});

describe('UpdateBanner Reload (14 D-14, UI-SPEC W2 loading)', () => {
  it('goes pending as "Reloading", ignores a second press and reloads this tab once the new version takes over', async () => {
    const { store, reloadPage, options } = await startedStore();
    renderBanner(store);
    act(() => {
      options?.onNeedRefresh?.();
    });
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Reload' }));
    const button = screen.getByRole('button', { name: 'Reloading' });
    expect(button).toHaveAttribute('aria-busy', 'true');
    await user.click(button);

    expect(updateCalls.count).toBe(1);
    expect(reloadPage).not.toHaveBeenCalled();
    act(() => {
      options?.onNeedReload?.();
    });
    expect(reloadPage).toHaveBeenCalledTimes(1);
  });

  it('stays, and does not reload, when another tab pressed Reload', async () => {
    const { store, reloadPage, options } = await startedStore();
    renderBanner(store);
    act(() => {
      options?.onNeedRefresh?.();
      options?.onNeedReload?.();
    });

    expect(reloadPage).not.toHaveBeenCalled();
    expect(screen.getByRole('button', { name: 'Reload' })).toBeInTheDocument();
  });

  it('returns to "Reload" 5 seconds after the press when the page is still there, and the banner stays', async () => {
    const { store, options } = await startedStore();
    renderBanner(store);
    act(() => {
      options?.onNeedRefresh?.();
    });
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });

    fireEvent.click(screen.getByRole('button', { name: 'Reload' }));
    act(() => {
      vi.advanceTimersByTime(4999);
    });
    expect(screen.getByRole('button', { name: 'Reloading' })).toBeInTheDocument();
    act(() => {
      vi.advanceTimersByTime(1);
    });

    expect(screen.getByRole('button', { name: 'Reload' })).not.toHaveAttribute('aria-busy');
    expect(screen.getByRole('region', { name: 'A new version is available.' })).toBeInTheDocument();
  });
});

describe('UpdateBanner accessibility', () => {
  it.each(['light', 'dark'] as const)('has zero axe violations shown and pending (theme %s)', async (theme) => {
    const { store, options } = await startedStore();
    const { container } = renderBanner(store, theme);
    act(() => {
      options?.onNeedRefresh?.();
    });
    await expectNoAxeViolations(container);

    await userEvent.click(screen.getByRole('button', { name: 'Reload' }));
    await expectNoAxeViolations(container);
  });
});
