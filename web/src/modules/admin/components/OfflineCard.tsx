// SPEC-GAP: OfflineCard
// The W3 offline screen (PERF-06; 14 D-15, D-29, D-31 to D-33; UI-SPEC W3). When an /admin document opens with no
// signal, the admin root boundaries show it in place of the asked page, with the address unchanged: the sign-in card look
// in Blush, the h1 "You're offline", one Try Again button and a polite status line. No icon, no picture, no data, and
// nothing is stored on the device. It sits outside the admin layouts, so the update banner never shows on it.
import clsx from 'clsx';
import { startTransition, useEffect, useRef, useState } from 'react';
import { useRevalidator, useRouteError } from 'react-router';
import { Button } from '@/components/actions/Button';
import { authPageRootClasses, loginCardClasses } from '@/components/layout/layout.recipe';
import { AdminRootErrorBoundary } from '@/core/routes/ErrorBoundary';
import { AUTH_COPY } from '@/modules/admin/authCopy';
import { AuthFrame } from '@/modules/admin/components/AuthFrame';
import { AuthHeader } from '@/modules/admin/components/AuthHeader';
import { isOfflineBoot, markRetry } from '@/modules/admin/offlineBoot';
import { offlineScreenClasses, offlineStatusClasses } from './pwa.recipe';

const noop = (): undefined => undefined;

export interface OfflineCardProps {
  /** The check is running: the button reads "Checking" and ignores presses. */
  pending?: boolean;
  /** The last check got no answer: the status line says so. */
  failed?: boolean;
  onTryAgain?: () => void;
  /** Moves focus to the h1 on show; the showcase demos pass false. */
  focusHeading?: boolean;
}

/** The W3 card: the header, Try Again and the status line. */
export function OfflineCard({
  pending = false,
  failed = false,
  onTryAgain = noop,
  focusHeading = true,
}: OfflineCardProps) {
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
      <Button variant="primary" size="lg" block pending={pending} onClick={onTryAgain}>
        {pending ? copy.checking : copy.tryAgain}
      </Button>
      <p role="status" className={offlineStatusClasses}>
        {failed && !pending ? copy.stillOffline : null}
      </p>
    </div>
  );
}

/**
 * The whole offline page: the auth frame in Blush with the card in `main#main`, titled "You're offline · CSPS Admin".
 * Try Again runs the route's loaders again. It is pending while the router revalidates; when that ends on this screen the
 * check failed, and an answer replaces this screen with the asked route. Nothing runs until Try Again is pressed (14 D-33).
 */
export function OfflineScreen() {
  const revalidator = useRevalidator();
  const checking = revalidator.state !== 'idle';
  const [presses, setPresses] = useState(0);
  // The press count when Try Again was last pressed, so a second press before the first one shows is ignored.
  const pressedAt = useRef(-1);
  useEffect(() => {
    document.title = AUTH_COPY.offline.documentTitle;
  }, []);
  const tryAgain = (): void => {
    if (checking || pressedAt.current === presses) {
      return;
    }
    pressedAt.current = presses;
    markRetry();
    // The same transition as the router's "loading" state, so the press never shows as failed before the check starts.
    startTransition(() => {
      setPresses(presses + 1);
    });
    void revalidator.revalidate();
  };
  const pending = checking;
  const failed = presses > 0 && !checking;
  return (
    <div data-theme="light" className={clsx(authPageRootClasses, offlineScreenClasses)}>
      <AuthFrame fill>
        <OfflineCard pending={pending} failed={failed} onTryAgain={tryAgain} />
      </AuthFrame>
    </div>
  );
}

/** The root boundary of the admin and sign-in branches: the offline screen at an offline boot, the admin error screen otherwise. */
export function AdminBootErrorBoundary() {
  const error = useRouteError();
  return isOfflineBoot(error) ? <OfflineScreen /> : <AdminRootErrorBoundary />;
}
