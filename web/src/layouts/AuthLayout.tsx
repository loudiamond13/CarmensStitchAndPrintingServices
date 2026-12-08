// The auth layout (App. E.5 frame, UI-SPEC Layout Contract "AuthLayout", spec §8.2; plan 04-26). Every sign-in screen
// renders inside it, always in Blush (`data-theme="light"`), whatever theme the admin shell saved. In keyboard order:
// the skip link, then the brand panel (slab, bands, the outlined "C", the logo, the quote; no landmark, nothing
// interactive), then the form column, which is the one `main#main` and holds the screen's card.
// The toast layer sits inside the page root, as in the other layouts. Like AdminLayout, this layout registers the
// session navigator (a session that ends in another tab can send this tab to sign in) so the public entry never
// imports the session module.
import { clsx } from 'clsx';
import { useEffect } from 'react';
import { Outlet, useNavigate } from 'react-router';
import { SkipLink } from '@/components/entry';
import { ToastProvider } from '@/components/feedback';
import { authPageRootClasses } from '@/components/layout/layout.recipe';
import { AuthFrame } from '@/modules/admin/components/AuthFrame';
import { UpdateBanner } from '@/modules/admin/components/UpdateBanner';
import { useAdminHeadTags } from '@/modules/admin/hooks/useAdminHeadTags';
import { useAppUpdate } from '@/modules/admin/hooks/useAppUpdate';
import { setNavigator } from '@/modules/admin/services/session';
import { tw } from '@/ui/tw';

// A column, so the sign-in frame takes only the height the update banner leaves and the page never scrolls for it (IN-02).
const authColumnClasses = tw('flex flex-col');

export default function AuthLayout() {
  // PERF-06 (14 D-12): the sign-in screens install the staff worker too, once per page load.
  useAppUpdate();
  useAdminHeadTags();
  // A session that ended on its own changes the page instantly, no fade (14 D-101).
  const navigate = useNavigate();
  useEffect(() => {
    setNavigator((to) => {
      void navigate(to);
    });
  }, [navigate]);
  return (
    <div data-theme="light" className={clsx(authPageRootClasses, authColumnClasses)}>
      <ToastProvider>
        <SkipLink />
        {/* W2: at the top of the page, after the skip link so the skip link stays the first stop (14 D-33). */}
        <UpdateBanner />
        <AuthFrame fill>
          <Outlet />
        </AuthFrame>
      </ToastProvider>
    </div>
  );
}
