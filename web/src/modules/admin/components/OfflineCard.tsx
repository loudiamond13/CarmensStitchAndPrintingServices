// SPEC-GAP: OfflineCard
// The W3 offline screen (PERF-06; 14 D-15, D-29, D-31 to D-33; UI-SPEC W3). When an /admin document opens with no
// signal, the admin root boundaries show it in place of the asked page, with the address unchanged: the sign-in card look
// in Blush, the h1 "You're offline", one Try Again button and a polite status line. No icon, no picture, no data, and
// nothing is stored on the device. It sits outside the admin layouts, so the update banner never shows on it.
import clsx from 'clsx';
import { useEffect, useRef } from 'react';
import { useRouteError } from 'react-router';
import { Button } from '@/components/actions/Button';
import { authPageRootClasses, loginCardClasses } from '@/components/layout/layout.recipe';
import { AdminRootErrorBoundary } from '@/core/routes/ErrorBoundary';
import { AUTH_COPY } from '@/modules/admin/authCopy';
import { AuthFrame } from '@/modules/admin/components/AuthFrame';
import { AuthHeader } from '@/modules/admin/components/AuthHeader';
import { isOfflineBoot } from '@/modules/admin/offlineBoot';
import { offlineScreenClasses, offlineStatusClasses } from './pwa.recipe';

export interface OfflineCardProps {
  /** Moves focus to the h1 on show; the showcase demos pass false. */
  focusHeading?: boolean;
}

/** The W3 card: the header, Try Again and the status line. */
export function OfflineCard({ focusHeading = true }: OfflineCardProps) {
  const copy = AUTH_COPY.offline;
  const headingRef = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    if (focusHeading) {
      headingRef.current?.focus();
    }
  }, [focusHeading]);
  return (
    <div className={loginCardClasses}>
      <AuthHeader title={copy.title} subline={copy.subline} headingRef={headingRef} />
      <Button variant="primary" size="lg" block>
        {copy.tryAgain}
      </Button>
      <p role="status" className={offlineStatusClasses} />
    </div>
  );
}

/** The whole offline page: the auth frame in Blush with the card in `main#main`, titled "You're offline · CSPS Admin". */
export function OfflineScreen() {
  useEffect(() => {
    document.title = AUTH_COPY.offline.documentTitle;
  }, []);
  return (
    <div data-theme="light" className={clsx(authPageRootClasses, offlineScreenClasses)}>
      <AuthFrame fill>
        <OfflineCard />
      </AuthFrame>
    </div>
  );
}

/** The root boundary of the admin and sign-in branches: the offline screen at an offline boot, the admin error screen otherwise. */
export function AdminBootErrorBoundary() {
  const error = useRouteError();
  return isOfflineBoot(error) ? <OfflineScreen /> : <AdminRootErrorBoundary />;
}
