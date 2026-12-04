// The admin route table (research Pattern 1 and 14b; UI-SPEC Layout Contract "Admin layout"; D-20 reversed in Phase 4).
//   - `adminRoutes` ships in every build, behind the session guard. The router loads this module on the first navigation
//     under /admin (D-42), so the public entry carries no admin route list. The `/admin` layout route's loader is the guard
//     (requireSessionLoader): it boots the session from the refresh cookie once, or redirects to /admin/login with a safe
//     return path. If the layout itself fails, AdminBootErrorBoundary shows the admin error screen in a page root of its
//     own, or the offline screen when the document opened with no signal (W3).
//   - Below it, the lazy pathless UrlStateLayout (the one NuqsAdapter around `<Outlet/>`, WEB-10), so the admin lists of
//     later phases keep their state in the URL. Its AdminRouteErrorBoundary shows the admin error screen inside the
//     shell's `main` when a page crashes or a page chunk fails to load.
//   - The index is the dashboard (DASH-01).
//   - The sign-in screens sit in a pathless AuthLayout branch beside the guarded layout, never under it. The four sign-in
//     routes (`admin/login`, `admin/login/verify`, `admin/login/new-password`, `admin/forgot-password`) sit under a
//     pathless route whose loader is the offline boot check (W3), and each of their loaders sends a live session to
//     /admin. The three email-link pages (`admin/reset-password`, `admin/accept-invite`, `admin/confirm-email`) have no
//     session check and keep their own failure with no signal (14 D-113).
//   - An unknown `/admin/...` address is the splat route inside the shell (D-89), not the public 404 page.
//   - `/admin/components` is the Component Showcase for Managers (D-30..D-33), a lazy chunk of its own.
//   - The dev-only table (the /dev previews) lives in ./devRoutes.tsx.
// Every lazy loader goes through lazyRoute() (plan 02-29). The loaders are created at module load, so they carry
// `@__PURE__` marks: an unused tree is then dropped whole, and its dynamic imports never become chunks.
import type { LoaderFunction, RouteObject } from 'react-router';
import { registerAllIcons } from '@/components/brand/allIcons';
import { AdminRouteErrorBoundary } from '@/core/routes/ErrorBoundary';
import { lazyRoute } from '@/core/routes/lazyRoute';
import { AdminBootErrorBoundary } from '@/modules/admin/components/OfflineCard';

// The staff-only icon drawings load with this table, before any staff screen renders (14 D-130).
registerAllIcons();

const adminLayout = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/layouts/AdminLayout')).default,
}));

const authLayout = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/layouts/AuthLayout')).default,
}));

const signInPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/SignInPage')).SignInRoute,
}));

const verifyCodePage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/VerifyCodePage')).VerifyCodeRoute,
}));

const newPasswordPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/NewPasswordPage')).NewPasswordRoute,
}));

const forgotPasswordPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/ForgotPasswordPage')).ForgotPasswordRoute,
}));

const resetPasswordPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/ResetPasswordPage')).ResetPasswordRoute,
}));

const acceptInvitePage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/AcceptInvitePage')).AcceptInviteRoute,
}));

const confirmEmailPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/ConfirmEmailPage')).ConfirmEmailRoute,
}));

const dashboardPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/DashboardPage')).DashboardRoute,
}));

const sessionsPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/SessionsPage')).SessionsRoute,
}));

const profilePage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/ProfilePage')).ProfileRoute,
}));

const usersPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/UsersPage')).UsersRoute,
}));

const expensesPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/ExpensesPage')).ExpensesRoute,
}));

const ordersPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/OrdersPage')).default,
}));

const orderPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/OrderPage')).default,
}));

const orderFormPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/OrderFormPage')).default,
}));

const deletedExpensesPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/DeletedExpensesPage')).DeletedExpensesRoute,
}));

const deletedOrdersPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/DeletedOrdersPage')).default,
}));

const deletedOrderPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/DeletedOrderPage')).default,
}));

const quoteRequestsPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/QuoteRequestsPage')).default,
}));

const quoteRequestPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/QuoteRequestPage')).default,
}));

const moneyPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/MoneyPage')).MoneyRoute,
}));

const staffMoneyPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/StaffMoneyPage')).StaffMoneyRoute,
}));

const settingsPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/SettingsPage')).SettingsRoute,
}));

const siteContentPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/SiteContentPage')).SiteContentRoute,
}));

const auditLogPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/AuditLogPage')).AuditLogRoute,
}));

const visitorStatsPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/VisitorStatsPage')).VisitorStatsRoute,
}));

const showcasePage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/ComponentShowcasePage')).ComponentShowcaseRoute,
}));

const notFoundPage = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/modules/admin/pages/AdminNotFoundPage')).AdminNotFoundPage,
}));

const urlStateLayout = /* @__PURE__ */ lazyRoute(async () => ({
  Component: (await import('@/lib/url-state/UrlStateLayout')).default,
}));

/** requireSessionLoader, loaded with the admin chunks so the public entry never carries the session code (PERF-01). */
const requireSession: LoaderFunction = async (args) =>
  (await import('@/modules/admin/guard')).requireSessionLoader(args);

/** requireManagerLoader (USER-08), loaded with the admin chunks as above. */
const requireManager: LoaderFunction = async (args) =>
  (await import('@/modules/admin/guard')).requireManagerLoader(args);

/** requireManagerLoader for Deleted Expenses: an Admin goes back to the expenses list, not to /admin (D-07). */
const requireManagerOrExpenses: LoaderFunction = async (args) =>
  (await import('@/modules/admin/guard')).requireManagerLoader(args, '/admin/expenses');

/** requireManagerLoader for Deleted Orders: an Admin goes back to the Orders list, not to /admin (D-23). */
const requireManagerOrOrders: LoaderFunction = async (args) =>
  (await import('@/modules/admin/guard')).requireManagerLoader(args, '/admin/orders');

/**
 * requireOtherStaffLoader for one person's money page (MONEY-03, D-42): an Admin goes to My Money before any request, and so does a
 * Manager who names their own id.
 */
const requireManagerOrMoney: LoaderFunction = async (args) =>
  (await import('@/modules/admin/guard')).requireOtherStaffLoader(args, '/admin/money');

/** redirectIfSignedInLoader, loaded with the admin chunks as above. */
const redirectIfSignedIn: LoaderFunction = async (args) =>
  (await import('@/modules/admin/guard')).redirectIfSignedInLoader(args);

/** offlineBootLoader (W3), loaded with the admin chunks as above. */
const offlineBoot: LoaderFunction = async () => (await import('@/modules/admin/guard')).offlineBootLoader();

export const adminRoutes: RouteObject[] = [
  {
    path: 'admin',
    ErrorBoundary: AdminBootErrorBoundary,
    lazy: adminLayout,
    loader: requireSession,
    children: [
      {
        ErrorBoundary: AdminRouteErrorBoundary,
        lazy: urlStateLayout,
        children: [
          // DASH-01: the dashboard is the landing page of the admin.
          { index: true, lazy: dashboardPage },
          { path: 'sessions', lazy: sessionsPage },
          { path: 'orders', lazy: ordersPage },
          // ORD-03: the New Order form. A static segment, so it wins over the dynamic orders/:id below.
          { path: 'orders/new', lazy: orderFormPage },
          // ORD-06, D-23: the Manager-only Deleted Orders page; an Admin is sent back to Orders by the loader. A static segment, so it wins over orders/:id below.
          { path: 'orders/deleted', loader: requireManagerOrOrders, lazy: deletedOrdersPage },
          // ORD-06, D-24: one deleted order, read-only, for Managers; an Admin is sent back to Orders by the loader.
          { path: 'orders/deleted/:id', loader: requireManagerOrOrders, lazy: deletedOrderPage },
          // ORD-07: one order. The static segments (orders/new, orders/deleted) win over this dynamic one.
          { path: 'orders/:id', lazy: orderPage },
          // ORD-15: Edit Order, the customer details, dates and notes of one order (D-28, D-46). The same lazy page as orders/new.
          { path: 'orders/:id/edit', lazy: orderFormPage },
          // INQ-05, D-13: the Quote Requests inbox, for both roles.
          { path: 'quote-requests', lazy: quoteRequestsPage },
          // INQ-05, D-13: one quote request, for both roles; the inbox name link opens it.
          { path: 'quote-requests/:id', lazy: quoteRequestPage },
          { path: 'expenses', lazy: expensesPage },
          // D-03, D-07: a Manager-only page under Company Expenses; an Admin is sent back to the list by the loader.
          { path: 'expenses/deleted', loader: requireManagerOrExpenses, lazy: deletedExpensesPage },
          // D-39: My Money, the caller's own money on hand, for both roles; a Manager also gets the tabs Mine and All Staff (D-42).
          { path: 'money', lazy: moneyPage },
          // D-42, MONEY-03: one person's money, for Managers. An Admin and the Manager's own id are sent to My Money by the loader.
          { path: 'money/staff/:userId', loader: requireManagerOrMoney, lazy: staffMoneyPage },
          { path: 'users', loader: requireManager, lazy: usersPage },
          { path: 'audit-log', loader: requireManager, lazy: auditLogPage },
          // D-14: the Manager-only Settings page (expense categories); an Admin is sent to /admin by the loader.
          { path: 'settings', loader: requireManager, lazy: settingsPage },
          // D-27: the Manager-only Site Content page (the public website's words, hours, products and gallery); an Admin is sent to /admin by the loader.
          // D-34, CONT-02: the splat also carries the Manager-only product line editor (`products/new`, `products/{id}`): the page reads the rest of the address, so the shared entry grows by almost nothing (PERF-01: Contact has no room).
          { path: 'site-content/*', loader: requireManager, lazy: siteContentPage },
          // ANL-08, D-23: the Manager-only Visitor Stats page; an Admin is sent to /admin by the loader.
          { path: 'visitor-stats', loader: requireManager, lazy: visitorStatsPage },
          // D-30, D-31: the living style guide, for Managers only and in no navigation (the page is a lazy chunk, D-33).
          { path: 'components', loader: requireManager, lazy: showcasePage },
          { path: 'profile', lazy: profilePage },
          // D-89: any other /admin/... address shows the in-shell Page not found screen, behind the same sign-in guard.
          { path: '*', lazy: notFoundPage },
        ],
      },
    ],
  },
  // The sign-in screens: in the auth layout, outside the guard (a guarded splat would redirect them to themselves).
  {
    ErrorBoundary: AdminBootErrorBoundary,
    lazy: authLayout,
    children: [
      // W3: the boot check sits above the in-frame boundary, so an offline boot reaches the root boundary above.
      {
        loader: offlineBoot,
        children: [
          {
            ErrorBoundary: AdminRouteErrorBoundary,
            children: [
              { path: 'admin/login', loader: redirectIfSignedIn, lazy: signInPage },
              { path: 'admin/login/verify', loader: redirectIfSignedIn, lazy: verifyCodePage },
              { path: 'admin/login/new-password', loader: redirectIfSignedIn, lazy: newPasswordPage },
              { path: 'admin/forgot-password', loader: redirectIfSignedIn, lazy: forgotPasswordPage },
            ],
          },
        ],
      },
      {
        ErrorBoundary: AdminRouteErrorBoundary,
        children: [
          // No sign-in check: a reset link works signed in or not.
          { path: 'admin/reset-password', lazy: resetPasswordPage },
          // No sign-in check: an invite link works signed in or not.
          { path: 'admin/accept-invite', lazy: acceptInvitePage },
          // No sign-in check: an email change link works signed in or not.
          { path: 'admin/confirm-email', lazy: confirmEmailPage },
        ],
      },
    ],
  },
];
