// The admin layout (UI-SPEC Layout Contract "Admin layout", spec §8.1, App. E.6 shell; WEB-05, A11Y-01, A11Y-02).
// It ships in every build behind sign-in (plan 04-25); the dev routes mount it too, with a placeholder user. The page root (the `.s-page` look, `data-theme`)
// holds, in keyboard order, the skip link and the App. E.6 frame (AdminFrame):
//   - the side column (`data-ui="s-admin-side"`) with the Sidebar: 248px, a 72px icon rail from 768 to 1023px (the
//     rail looks are `pg-tablet:in-data-[ui=s-admin-side]:` variants in the navigation recipes), hidden on phones;
//   - the main column (`data-ui="s-admin-main"`): the sticky Topbar, the W2 update banner (14 D-14), `main#main` in the
//     `.s-body` look, and the phone tab bar.
// After the frame comes the phone navigation drawer (SPEC-GAP MobileNavDrawer, plan 02-32): the Topbar's "Open
// navigation" button opens it (`aria-expanded`, `aria-controls`), it holds a second Sidebar for the same section, and
// while it is open the frame behind it is `inert`, so neither the keyboard nor assistive technology reaches the page
// under the scrim.
// The toast layer sits inside the page root after the frame (ToastProvider, plan 02-21), so toasts take the theme.
// The signed-in user comes from the route's loader data (the session user, or Carmen Reyes on the dev routes), kept in step
// with the session: after a profile save the session is refreshed and the Sidebar chip and Topbar show the new name at once
// (PROF-01). Logout (in
// the Sidebar, the drawer and the Topbar's user menu) signs out and goes to /admin/login; when the server call fails the
// person stays signed in on the page and a danger toast says so.
// Theme (D-13, PROF-04): one state (useThemeState): read once in a lazy useState initializer (no inline script), Blush when
// nothing valid is saved, written on every change; a storage that throws leaves it working in memory (theme.ts). The
// Topbar toggle and any page (the Appearance tab of My Profile) change it, the pages through the Outlet context.
// While a page chunk loads, `main` is busy and shows a skeleton page head (Skeleton 40% × 34, then 60% × 14) in the
// page head's place (UI-SPEC UI Considerations: loading, route chunks).
import { useEffect, useId, useRef, useState, type ReactNode } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { Outlet, useLoaderData, useLocation, useNavigate, useNavigation } from 'react-router';
import { SkipLink } from '@/components/entry';
import { Skeleton, ToastProvider, useToast } from '@/components/feedback';
import { pageRootClasses } from '@/components/layout/layout.recipe';
import { MobileNavDrawer, Sidebar, Topbar, type AdminSection, type SidebarProps } from '@/components/navigation';
import { useTransitionNavigate } from '@/hooks/useTransitionNavigate';
import {
  adminBodyClasses,
  adminClasses,
  adminMainClasses,
  adminSideClasses,
  skeletonHeadClasses,
} from '@/modules/admin/components/admin.recipe';
import { SignOutOthersDialog } from '@/modules/admin/components/SignOutOthersDialog';
import { UpdateBanner } from '@/modules/admin/components/UpdateBanner';
import { ADMIN_COPY } from '@/modules/admin/copy';
import { adminNavItemForPath, isShellUser, type ShellUser } from '@/modules/admin/sections';
import { usePostSignInToast } from '@/modules/admin/hooks/usePostSignInToast';
import { useThemeState, type AdminThemeContext } from '@/modules/admin/hooks/useAdminTheme';
import { useAdminHeadTags } from '@/modules/admin/hooks/useAdminHeadTags';
import { useAppUpdate } from '@/modules/admin/hooks/useAppUpdate';
import { useSession } from '@/modules/admin/hooks/useSession';
import { useSessionCapWarning } from '@/modules/admin/hooks/useSessionCapWarning';
import { shownNewQuoteCount, useNewQuoteCountQuery } from '@/modules/admin/hooks/useNewQuoteCountQuery';
import { refreshAfterSignedOutOthers } from '@/modules/admin/hooks/useSessionsQuery';
import { setNavigator, signOut, type SessionUser } from '@/modules/admin/services/session';
import { TabBar } from '@/modules/admin/components/TabBar';
import type { Theme } from '@/modules/admin/theme';

/** The signed-in devices page (D-43); the user menu links to it. */
const SESSIONS_PATH = '/admin/sessions';

/** The skeleton page head shown while a page chunk loads. */
function SkeletonPageHead() {
  return (
    <div className={skeletonHeadClasses}>
      <Skeleton width="40%" height={34} />
      <Skeleton width="60%" height={14} />
    </div>
  );
}

export interface AdminFrameProps {
  /** The current section (sidebar and tab bar); none for a path that is no section. */
  section: AdminSection | undefined;
  /** Who is signed in: shown in the Sidebar chip and the Topbar's user menu. */
  user: ShellUser;
  theme: Theme;
  onToggleTheme?: (() => void) | undefined;
  onLogout?: (() => void) | undefined;
  /** "Signed-in Devices" in the Topbar's user menu goes here. */
  devicesPath?: string | undefined;
  /** "Sign Out Other Devices" in the Topbar's user menu. */
  onSignOutOthers?: (() => void) | undefined;
  /** Enter in the Topbar search (D-53). */
  onSearch?: ((text: string) => void) | undefined;
  /** A route chunk is loading: `main` is busy. */
  loading?: boolean | undefined;
  /** Adds the Audit Log item to the sidebar and the drawer (OQ-2); the real shell sets it, the dev scenarios do not. */
  withAuditLog?: boolean | undefined;
  /** Adds the My Money item after Company Expenses to the sidebar and the drawer (D-39); the real shell sets it, the dev scenarios do not. */
  withMoney?: boolean | undefined;
  /** Adds the Quote Requests item after Orders to the sidebar and the drawer (D-19) and the Quotes tab (D-30); the real shell sets it, the dev scenarios do not. */
  withQuoteRequests?: boolean | undefined;
  /** The New counts per section (D-14): the Quote Requests item shows its count. */
  counts?: SidebarProps['counts'];
  /** The W2 update banner, between the Topbar and `main` (14 D-14); the real shell sets it, the dev scenarios do not. */
  banner?: ReactNode;
  children?: ReactNode;
}

/**
 * The App. E.6 frame: the side column with the Sidebar, then the Topbar, `main` and the tab bar in the main column; then
 * the phone navigation drawer, which the frame owns (its state, and `inert` on the frame while it is open).
 */
export function AdminFrame({
  section,
  user,
  theme,
  onToggleTheme,
  onLogout,
  devicesPath,
  onSignOutOthers,
  onSearch,
  loading = false,
  withAuditLog = false,
  withMoney = false,
  withQuoteRequests = false,
  counts,
  banner,
  children,
}: AdminFrameProps) {
  const [navOpen, setNavOpen] = useState(false);
  const drawerId = useId();
  return (
    <>
      <div className={adminClasses} inert={navOpen}>
        <div data-ui="s-admin-side" className={adminSideClasses}>
          <Sidebar
            active={section ?? null}
            role={user.role}
            user={user}
            onLogout={onLogout}
            withAuditLog={withAuditLog}
            withMoney={withMoney}
            withQuoteRequests={withQuoteRequests}
            counts={counts}
          />
        </div>
        <div data-ui="s-admin-main" className={adminMainClasses}>
          <Topbar
            user={user}
            role={user.role}
            theme={theme}
            onToggleTheme={onToggleTheme}
            onLogout={onLogout}
            devicesPath={devicesPath}
            onSignOutOthers={onSignOutOthers}
            onSearch={onSearch}
            onMenu={() => {
              setNavOpen(true);
            }}
            menuExpanded={navOpen}
            menuControls={drawerId}
          />
          {banner}
          <main id="main" tabIndex={-1} aria-busy={loading ? true : undefined} className={adminBodyClasses}>
            {loading ? <SkeletonPageHead /> : children}
          </main>
          <TabBar active={section} withQuotes={withQuoteRequests} counts={counts} />
        </div>
      </div>
      <MobileNavDrawer
        id={drawerId}
        open={navOpen}
        onClose={() => {
          setNavOpen(false);
        }}
      >
        <Sidebar
          active={section ?? null}
          role={user.role}
          user={user}
          onLogout={onLogout}
          withAuditLog={withAuditLog}
          withMoney={withMoney}
          withQuoteRequests={withQuoteRequests}
          counts={counts}
          noTransition
        />
      </MobileNavDrawer>
    </>
  );
}

/**
 * Who the shell shows. The route loader's user is the session user as it was when the route loaded; while the same person
 * is signed in, the session's copy is the fresh one (a renamed profile). Any other loader user (the dev routes' placeholder)
 * is shown as it is.
 */
function currentShellUser(loaderUser: unknown, sessionUser: SessionUser | null): unknown {
  const sameAccount =
    sessionUser !== null &&
    typeof loaderUser === 'object' &&
    loaderUser !== null &&
    'id' in loaderUser &&
    loaderUser.id === sessionUser.id;
  return sameAccount ? sessionUser : loaderUser;
}

/** The frame for the current path. Logout leaves for /admin/login once the server ended the session; if not, a toast says so. */
function AdminShell({ themeContext }: { themeContext: AdminThemeContext }) {
  const navigate = useTransitionNavigate();
  // No page fade: URL state only (14 D-33) and a session that ended on its own (14 D-101).
  const navigateInPlace = useNavigate();
  const { pathname } = useLocation();
  // The router matches paths without regard to case, so this does too.
  const onOrders = pathname.replace(/\/+$/, '').toLowerCase() === '/admin/orders';
  const loading = useNavigation().state === 'loading';
  const [signOutOthersOpen, setSignOutOthersOpen] = useState(false);
  const queryClient = useQueryClient();
  const toast = useToast();
  const failureToast = useRef<number | null>(null);
  useSessionCapWarning();
  usePostSignInToast();
  const loaderUser: unknown = useLoaderData();
  const { user: sessionUser } = useSession();
  const user = currentShellUser(loaderUser, sessionUser);
  // The dev routes have no one signed in, so they ask for no count.
  const newCount = shownNewQuoteCount(useNewQuoteCountQuery({ enabled: sessionUser !== null }));
  // The session module navigates (a session that ended in this or another tab) without importing the router.
  useEffect(() => {
    setNavigator((to) => {
      void navigateInPlace(to);
    });
  }, [navigateInPlace]);
  if (!isShellUser(user)) {
    throw new Error('The admin layout route has no signed-in user.');
  }
  return (
    <>
      <AdminFrame
        section={adminNavItemForPath(pathname)?.id}
        user={user}
        theme={themeContext.theme}
        onToggleTheme={() => {
          themeContext.setTheme(themeContext.theme === 'light' ? 'dark' : 'light');
        }}
        onLogout={() => {
          if (failureToast.current !== null) {
            toast.dismiss(failureToast.current);
            failureToast.current = null;
          }
          void signOut().then((ended) => {
            if (ended) {
              void navigate('/admin/login');
            } else {
              failureToast.current = toast.show({
                tone: 'danger',
                title: ADMIN_COPY.signOutFailed.title,
                message: ADMIN_COPY.signOutFailed.message,
              });
            }
          });
        }}
        devicesPath={SESSIONS_PATH}
        onSignOutOthers={() => {
          setSignOutOthersOpen(true);
        }}
        onSearch={(text) => {
          // D-53: Orders opens with only this search; an empty search stays where it is.
          const q = text.trim();
          if (q !== '') {
            // From another page this is a page change; on Orders only the search changes, so no fade (14 D-33).
            void (onOrders ? navigateInPlace : navigate)(`/admin/orders?q=${encodeURIComponent(q)}`);
          }
        }}
        loading={loading}
        withAuditLog
        withMoney
        withQuoteRequests
        counts={newCount === undefined ? undefined : { quotes: newCount }}
        banner={<UpdateBanner />}
      >
        <Outlet context={themeContext} />
      </AdminFrame>
      {/* The menu puts focus on its button before this opens, so the dialog's focus trap returns there on close. It stays
          mounted so its exit animation plays (D-39). */}
      <SignOutOthersDialog
        open={signOutOthersOpen}
        onSignedOut={() => {
          refreshAfterSignedOutOthers(queryClient);
        }}
        onClose={() => {
          setSignOutOthersOpen(false);
        }}
      />
    </>
  );
}

export default function AdminLayout() {
  const themeContext = useThemeState();
  // PERF-06 (14 D-12): the staff worker registers here and in AuthLayout only, once per page load.
  useAppUpdate();
  useAdminHeadTags();
  return (
    <div data-theme={themeContext.theme} data-fill="viewport" className={pageRootClasses}>
      <ToastProvider>
        <SkipLink />
        <AdminShell themeContext={themeContext} />
      </ToastProvider>
    </div>
  );
}
