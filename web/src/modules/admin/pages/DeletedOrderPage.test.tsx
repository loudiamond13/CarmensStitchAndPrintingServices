import { QueryClientProvider, type QueryClient } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { delay } from 'msw';
import { NuqsTestingAdapter, type OnUrlUpdateFunction } from 'nuqs/adapters/testing';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ToastProvider } from '@/components/feedback';
import { createQueryClient } from '@/lib/query/queryClient';
import { orderSearchParams, URL_STATE_DEFAULTS } from '@/lib/url-state/defaultOptions';
import DeletedOrderPage from '@/modules/admin/pages/DeletedOrderPage';
import { acceptSession, clearSession } from '@/modules/admin/services/session';
import {
  deletedOrderDetail,
  deletedOrdersBackend,
  deletedOrderList,
  deletedProblem,
  type DeletedOrderDetailFixture,
  type DeletedOrdersOptions,
} from '@/test/deletedOrderFixtures';
import { expectNoAxeViolations } from '@/test/axe';
import { buildOrderDetail, creditOrder, order0148, orderImage, orderRefund } from '@/test/orderFixtures';
import { sessionResponse } from '@/test/sessionFixtures';
import { allowViewTransitions, forgetViewTransitions } from '@/test/viewTransitionSpy';
import { inStrictMode } from '@/test/strictMode';

// X2 Deleted order, /admin/orders/deleted/:id (ORD-06, ORD-07, D-24, D-57; plan 08-23): the order page with every write removed, a
// banner saying who deleted it and when, and only Restore Order and Delete Order Permanently.

let queryClient: QueryClient;

beforeEach(() => {
  clearSession();
  acceptSession(sessionResponse());
  queryClient = createQueryClient();
});

afterEach(() => {
  forgetViewTransitions();
  queryClient.clear();
  clearSession();
});

interface RenderOptions {
  search?: string;
  onUrlUpdate?: OnUrlUpdateFunction | undefined;
  id?: string;
}

/** Opens the deleted view in a data router, with the lists and the live order page as stand-ins to land on. */
function renderPage({ search = '', onUrlUpdate, id = order0148.id }: RenderOptions = {}) {
  const router = createMemoryRouter(
    [
      { path: '/admin/orders', element: <p>The orders list</p> },
      { path: '/admin/orders/deleted', element: <p>The deleted list</p> },
      { path: '/admin/orders/deleted/:id', element: <DeletedOrderPage /> },
      { path: '/admin/orders/:id', element: <p>The live order page</p> },
    ],
    { initialEntries: [`/admin/orders/deleted/${id}${search}`] },
  );
  const view = render(
    <QueryClientProvider client={queryClient}>
      <NuqsTestingAdapter
        searchParams={search}
        {...(onUrlUpdate === undefined ? {} : { onUrlUpdate })}
        defaultOptions={URL_STATE_DEFAULTS}
        processUrlSearchParams={orderSearchParams}
        hasMemory
      >
        <ToastProvider>
          <RouterProvider router={router} />
        </ToastProvider>
      </NuqsTestingAdapter>
    </QueryClientProvider>,
  );
  return { ...view, router };
}

function backend(
  detail: DeletedOrderDetailFixture = deletedOrderDetail(),
  options: Partial<Omit<DeletedOrdersOptions, 'list' | 'detail'>> = {},
) {
  return deletedOrdersBackend({ list: deletedOrderList([]), detail, ...options });
}

async function loaded(): Promise<void> {
  await screen.findByRole('heading', { level: 1, name: 'ORD-2026-0148' });
}

describe('the page, read-only (ORD-06, D-24)', () => {
  it('shows the order number, status, subline and the Items rows from the deleted read', async () => {
    const calls = backend();
    renderPage();

    await loaded();
    expect(screen.getByText('In Production')).toBeVisible();
    expect(await screen.findByText(/Ordered Sep 28, 2026/)).toHaveTextContent(
      'Brgy. San Roque Ballers · Juan Dela Cruz · Ordered Sep 28, 2026',
    );
    const table = await screen.findByRole('table', { name: 'Order items' });
    expect(within(table).getAllByRole('row')).toHaveLength(7);
    expect(within(table).getByText('Jersey top, sublimated, names and numbers')).toBeVisible();
    expect(calls.reads).toEqual([order0148.id]);
  });

  it('shows the totals panel with Order Expenses and Estimated Profit, and the customer card and history', async () => {
    backend();
    renderPage();

    await loaded();
    const panel = screen.getByRole('region', { name: 'Totals' });
    expect(within(panel).getByText('Total').nextSibling).toHaveTextContent('₱21,327.50');
    expect(within(panel).getByText('Order Expenses').nextSibling).toHaveTextContent('₱6,065.00');
    expect(within(panel).getByText('Estimated Profit').nextSibling).toHaveTextContent('₱15,262.50');
    expect(within(screen.getByRole('region', { name: 'Customer' })).getByText('Juan Dela Cruz')).toBeVisible();
    expect(screen.getByText('Status history')).toBeVisible();
  });

  it('draws no Public website card: a deleted order is off the website (D-15)', async () => {
    backend();
    renderPage();

    await loaded();

    expect(screen.queryByRole('region', { name: 'Public website' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Edit public website settings' })).not.toBeInTheDocument();
  });

  it('is read-only: no Change Status, Edit Details, Delete Order, Add button, row action, Record Refund or Edit link', async () => {
    const cleared = buildOrderDetail({
      ...creditOrder,
      refunds: [orderRefund('2026-10-08', 100, 'Part refund')],
    });
    backend(deletedOrderDetail(cleared));
    const user = userEvent.setup();
    renderPage({ id: cleared.id });

    await screen.findByRole('heading', { level: 1, name: cleared.number });
    const noWrites = (): void => {
      expect(screen.queryByRole('button', { name: /Change Status/ })).toBeNull();
      expect(screen.queryByRole('link', { name: /Edit/ })).toBeNull();
      expect(screen.queryByRole('button', { name: /^Delete Order$/ })).toBeNull();
      expect(screen.queryByRole('button', { name: /^Add / })).toBeNull();
      expect(screen.queryByRole('button', { name: /^(Edit|Delete) (?!Order Permanently$)/ })).toBeNull();
      expect(screen.queryByRole('button', { name: 'Record Refund' })).toBeNull();
    };
    noWrites();
    for (const tab of [/^Payments/, /^Discounts/, /^Expenses/, /^Refunds/]) {
      await user.click(screen.getByRole('tab', { name: tab }));
      noWrites();
    }
  });

  it('offers only Restore Order and Delete Order Permanently', async () => {
    backend();
    renderPage();

    await loaded();
    const banner = screen.getByText(/This order was deleted on/).closest('div')?.parentElement;
    if (banner === null || banner === undefined) throw new Error('No banner');
    expect(
      within(banner)
        .getAllByRole('button')
        .map((button) => button.textContent),
    ).toEqual(['Restore Order', 'Delete Order Permanently']);
  });

  it('has no axe violations', async () => {
    backend();
    const { container } = renderPage();

    await loaded();
    await expectNoAxeViolations(container);
  });
});

describe('the Images card (D-20, 08 D-24, UIC-2)', () => {
  it('no longer says image uploads are coming soon', async () => {
    backend();
    renderPage();

    await loaded();
    expect(screen.getByRole('heading', { level: 2, name: 'Images' })).toBeVisible();
    expect(screen.queryByText('Image uploads are coming soon.')).not.toBeInTheDocument();
  });

  it('shows the photos of the deleted order read-only, and a thumb opens the viewer', async () => {
    const photos = buildOrderDetail({ images: [orderImage(1), orderImage(2)] });
    backend(deletedOrderDetail(photos));
    const user = userEvent.setup();
    const { container } = renderPage({ id: photos.id });

    await loaded();
    const list = await screen.findByRole('list', { name: 'Order photos' });
    expect(within(list).getAllByRole('listitem')).toHaveLength(2);
    expect(screen.queryByRole('button', { name: 'browse' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Choose Photos' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /^(Move photo|Edit description|Delete photo|Make cover)/ })).toBeNull();
    await expectNoAxeViolations(container);

    const thumb = screen.getByRole('button', { name: 'Open photo 2 of 2: Order ORD-2026-0148 photo 2' });
    await user.click(thumb);
    const dialog = await screen.findByRole('dialog', { name: 'Order photos' });
    expect(within(dialog).getByText('Photo 2 of 2')).toBeVisible();
    await user.keyboard('{Escape}');
    await waitFor(() => {
      expect(thumb).toHaveFocus();
    });
  });

  it('says No photos on this order. when the deleted order has none', async () => {
    backend();
    renderPage();

    await loaded();
    expect(await screen.findByText('No photos on this order.')).toBeVisible();
  });
});

describe('the banner (D-57)', () => {
  it('says when the order was deleted, in Manila time, and by whom', async () => {
    backend();
    renderPage();

    await loaded();
    expect(screen.getByText('This order was deleted on Oct 12, 2026, 3:42 PM by Carmen Reyes.')).toBeVisible();
    expect(screen.getByText("It counts nowhere until it's restored.")).toBeVisible();
  });

  it('leaves the name out when no person deleted it', async () => {
    backend(deletedOrderDetail(order0148, { deletedBy: null }));
    renderPage();

    await loaded();
    expect(screen.getByText('This order was deleted on Oct 12, 2026, 3:42 PM.')).toBeVisible();
  });
});

describe('the back link and the tab', () => {
  it('reads Deleted Orders and goes to the deleted list', async () => {
    backend();
    const user = userEvent.setup();
    const { router } = renderPage();

    await loaded();
    const link = screen.getByRole('link', { name: 'Deleted Orders' });
    expect(link).toHaveAttribute('href', '/admin/orders/deleted');
    await user.click(link);
    expect(await screen.findByText('The deleted list')).toBeVisible();
    expect(router.state.location.pathname).toBe('/admin/orders/deleted');
  });

  it('selects Payments for ?tab=payments and writes the tab to the URL when one is chosen', async () => {
    backend();
    const user = userEvent.setup();
    const updates: string[] = [];
    renderPage({ search: '?tab=payments', onUrlUpdate: (event) => updates.push(event.queryString) });

    expect(await screen.findByRole('tab', { name: /^Payments/ })).toHaveAttribute('aria-selected', 'true');
    await user.click(screen.getByRole('tab', { name: /^Expenses/ }));
    await waitFor(() => {
      expect(updates).toContain('?tab=expenses');
    });
  });
});

describe('Restore Order (D-23, D-57)', () => {
  it('sends one POST with an Idempotency-Key, goes to the live order and toasts Order restored', async () => {
    const calls = backend(deletedOrderDetail(), {
      restore: async () => {
        await delay(80);
        return new Response(null, { status: 204 });
      },
    });
    const user = userEvent.setup();
    const { router } = renderPage();

    await loaded();
    await user.dblClick(screen.getByRole('button', { name: 'Restore Order' }));

    expect(await screen.findByText('The live order page')).toBeVisible();
    expect(router.state.location.pathname).toBe(`/admin/orders/${order0148.id}`);
    expect(await screen.findByText('Order restored')).toBeVisible();
    expect(calls.restores).toHaveLength(1);
    expect(calls.restores[0]?.id).toBe(order0148.id);
    expect(calls.restores[0]?.key).toMatch(/^[0-9a-f-]{36}$/);
  });

  it('shows Restoring while the answer is on its way', async () => {
    let release: () => void = () => undefined;
    backend(deletedOrderDetail(), {
      restore: () =>
        new Promise<Response>((resolve) => {
          release = () => {
            resolve(new Response(null, { status: 204 }));
          };
        }),
    });
    const user = userEvent.setup();
    renderPage();

    await loaded();
    await user.click(screen.getByRole('button', { name: 'Restore Order' }));
    const pending = await screen.findByRole('button', { name: 'Restoring' });
    expect(pending).toHaveAttribute('aria-busy', 'true');

    release();
    expect(await screen.findByText('The live order page')).toBeVisible();
  });

  it('stays on the page and shows a danger toast when the restore fails', async () => {
    backend(deletedOrderDetail(), { restore: () => deletedProblem(500) });
    const user = userEvent.setup();
    const { router } = renderPage();

    await loaded();
    await user.click(screen.getByRole('button', { name: 'Restore Order' }));

    expect(await screen.findByText("Couldn't restore ORD-2026-0148")).toBeVisible();
    expect(router.state.location.pathname).toBe(`/admin/orders/deleted/${order0148.id}`);
  });
});

describe('Delete Order Permanently (07 D-28, D-57)', () => {
  it('opens the counts dialog, and the exact number deletes it and goes back to the deleted list', async () => {
    const calls = backend();
    const user = userEvent.setup();
    const { router } = renderPage();

    await loaded();
    await user.click(screen.getByRole('button', { name: 'Delete Order Permanently' }));
    const dialog = await screen.findByRole('dialog', { name: 'Delete ORD-2026-0148 permanently?' });
    const confirm = within(dialog).getByRole('button', { name: 'Delete Order Permanently' });
    expect(confirm).toBeDisabled();
    await user.type(within(dialog).getByRole('textbox'), 'ORD-2026-0148');
    await waitFor(() => {
      expect(confirm).toBeEnabled();
    });
    await user.click(confirm);

    expect(await screen.findByText('The deleted list')).toBeVisible();
    expect(router.state.location.pathname).toBe('/admin/orders/deleted');
    expect(await screen.findByText('Order permanently deleted')).toBeVisible();
    expect(calls.purges).toEqual([{ id: order0148.id, confirm: 'ORD-2026-0148', key: null }]);
  });
});

describe('the permanent-delete dialog keeps its own read (WR-04)', () => {
  const pageKey = ['order-deleted', order0148.id];

  it('does not read the page query again when the dialog opens', async () => {
    const calls = backend();
    const user = userEvent.setup();
    renderPage();

    await loaded();
    await user.click(screen.getByRole('button', { name: 'Delete Order Permanently' }));
    const dialog = await screen.findByRole('dialog', { name: 'Delete ORD-2026-0148 permanently?' });
    await waitFor(() => {
      expect(within(dialog).getByText(/This will also delete/)).toBeVisible();
    });

    expect(calls.reads).toHaveLength(2);
    expect(queryClient.getQueryState(pageKey)?.dataUpdateCount).toBe(1);
  });

  it('does not put the page in its not-found state when only the dialog read answers 404', async () => {
    let reads = 0;
    deletedOrdersBackend({
      list: deletedOrderList([]),
      detail: () => {
        reads += 1;
        return reads === 1 ? deletedOrderDetail() : deletedProblem(404);
      },
    });
    const pageErrors: unknown[] = [];
    const stop = queryClient.getQueryCache().subscribe((event) => {
      if (
        event.type === 'updated' &&
        event.action.type === 'error' &&
        event.query.queryHash === JSON.stringify(pageKey)
      ) {
        pageErrors.push(event.action.error);
      }
    });
    const user = userEvent.setup();
    const { router } = renderPage();

    await loaded();
    await user.click(screen.getByRole('button', { name: 'Delete Order Permanently' }));

    expect(await screen.findByText('The deleted list')).toBeVisible();
    expect(router.state.location.pathname).toBe('/admin/orders/deleted');
    expect(pageErrors).toEqual([]);
    stop();
  });
});

describe('the document title', () => {
  it('sets the document title to the number with (deleted)', async () => {
    backend();
    renderPage();

    await loaded();
    await waitFor(() => {
      expect(document.title).toBe('ORD-2026-0148 (deleted) · CSPS Admin');
    });
  });
});

describe('loading, failure and not found (UIC-14, UIC-18, UIC-19)', () => {
  it('shows skeletons in a region named Loading order… on the first load', async () => {
    let release: (detail: DeletedOrderDetailFixture) => void = () => undefined;
    deletedOrdersBackend({
      list: deletedOrderList([]),
      detail: () =>
        new Promise<DeletedOrderDetailFixture>((resolve) => {
          release = resolve;
        }),
    });
    const { container } = renderPage();

    expect(await screen.findByText('Loading order…')).toBeInTheDocument();
    expect(container.querySelector('[aria-busy="true"]')).not.toBeNull();
    expect(screen.queryByRole('heading', { level: 1 })).toBeNull();

    release(deletedOrderDetail());
    await loaded();
    expect(screen.getByText('Order loaded.')).toBeInTheDocument();
  });

  it("shows This order isn't in Deleted Orders. with Back to Deleted Orders for a 404", async () => {
    deletedOrdersBackend({ list: deletedOrderList([]), detail: () => deletedProblem(404) });
    const { container } = renderPage();

    expect(await screen.findByText("This order isn't in Deleted Orders.")).toBeVisible();
    expect(screen.getByText('It may have been restored or deleted for good.')).toBeVisible();
    expect(screen.getByRole('link', { name: 'Back to Deleted Orders' })).toHaveAttribute(
      'href',
      '/admin/orders/deleted',
    );
    expect(screen.queryByRole('button', { name: 'Try Again' })).toBeNull();
    expect(screen.queryByRole('heading', { level: 1 })).toBeNull();
    await expectNoAxeViolations(container);
  });

  it("shows Couldn't load this order. with Try Again for a 500, and Try Again reads the order again", async () => {
    let calls = 0;
    deletedOrdersBackend({
      list: deletedOrderList([]),
      detail: () => {
        calls += 1;
        return calls === 1 ? deletedProblem(500) : deletedOrderDetail();
      },
    });
    const user = userEvent.setup();
    const { container } = renderPage();

    expect(await screen.findByText("Couldn't load this order.")).toBeVisible();
    expect(screen.queryByRole('heading', { level: 1 })).toBeNull();
    await expectNoAxeViolations(container);

    await user.click(screen.getByRole('button', { name: 'Try Again' }));

    await loaded();
    expect(calls).toBe(2);
  });

  it('shows the access banner when the role was lost meanwhile (403)', async () => {
    deletedOrdersBackend({ list: deletedOrderList([]), detail: () => deletedProblem(403) });
    renderPage();

    expect(await screen.findByText("You don't have access to this")).toBeVisible();
    expect(screen.queryByRole('heading', { level: 1 })).toBeNull();
  });

  it('shows the not-in-Deleted-Orders page when Restore finds the order already restored (404)', async () => {
    let reads = 0;
    deletedOrdersBackend({
      list: deletedOrderList([]),
      detail: () => {
        reads += 1;
        return reads === 1 ? deletedOrderDetail() : deletedProblem(404);
      },
      restore: () => deletedProblem(404),
    });
    const user = userEvent.setup();
    renderPage();

    await loaded();
    await user.click(screen.getByRole('button', { name: 'Restore Order' }));

    expect(await screen.findByText("This order isn't in Deleted Orders.")).toBeVisible();
    expect(screen.getByRole('link', { name: 'Back to Deleted Orders' })).toBeVisible();
  });
});

describe('under StrictMode', () => {
  it('draws the deleted order and its tabs, whether the render is cached or fresh', async () => {
    backend();
    await inStrictMode(async () => {
      renderPage();

      await loaded();
      expect(await screen.findByRole('table', { name: 'Order items' })).toBeVisible();
    });
  });
});

// PERF-07, UI-SPEC W4: Restore and a permanent delete each leave for another page, so each asks for the fade.
describe('page fades (PERF-07, 14 D-33)', () => {
  const faded = expect.objectContaining({ viewTransition: true }) as unknown;

  it('fades to the live order after Restore Order', async () => {
    backend();
    allowViewTransitions();
    const user = userEvent.setup();
    const { router } = renderPage();
    await loaded();
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(undefined);

    await user.click(screen.getByRole('button', { name: 'Restore Order' }));

    await waitFor(() => {
      expect(navigate).toHaveBeenCalled();
    });
    expect(navigate).toHaveBeenCalledExactlyOnceWith(`/admin/orders/${order0148.id}`, faded);
  });

  it('fades to the deleted list after Delete Order Permanently', async () => {
    backend();
    allowViewTransitions();
    const user = userEvent.setup();
    const { router } = renderPage();
    await loaded();
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(undefined);

    await user.click(screen.getByRole('button', { name: 'Delete Order Permanently' }));
    const dialog = await screen.findByRole('dialog', { name: 'Delete ORD-2026-0148 permanently?' });
    const confirm = within(dialog).getByRole('button', { name: 'Delete Order Permanently' });
    await user.type(within(dialog).getByRole('textbox'), 'ORD-2026-0148');
    await waitFor(() => {
      expect(confirm).toBeEnabled();
    });
    await user.click(confirm);

    await waitFor(() => {
      expect(navigate).toHaveBeenCalled();
    });
    expect(navigate).toHaveBeenCalledExactlyOnceWith('/admin/orders/deleted', faded);
  });
});
