// SPEC-GAP: UpdateBanner
// The W2 update banner (PERF-06; 14 D-14, D-27, D-33; UI-SPEC W2). The polite region is always mounted and empty until a
// new version waits (the ToastProvider pattern, no role, so nothing is read twice). The strip then reads once, never
// takes focus, scrolls with the page and has no close button. Reload goes pending and reloads only this tab.
import { useId, useSyncExternalStore } from 'react';
import { Button } from '@/components/actions';
import { Icon } from '@/components/brand';
import { ADMIN_COPY } from '@/modules/admin/copy';
import { appUpdateStore, type AppUpdateStore } from '@/modules/admin/hooks/useAppUpdate';
import {
  updateBannerButtonClasses,
  updateBannerClasses,
  updateBannerHintClasses,
  updateBannerMessageClasses,
  updateBannerTextClasses,
} from './pwa.recipe';

export interface UpdateBannerProps {
  /** The store to read; the app's own by default, a demo store in the showcase. */
  store?: AppUpdateStore;
  /** Words added to the region's name, so each showcase copy has its own name. */
  label?: string;
}

export function UpdateBanner({ store = appUpdateStore, label }: UpdateBannerProps) {
  const { waiting, pending } = useSyncExternalStore(store.subscribe, store.getSnapshot);
  const messageId = useId();
  const copy = ADMIN_COPY.update;
  return (
    <div data-ui="update-banner" aria-live="polite">
      {waiting && (
        <section
          aria-labelledby={label === undefined ? messageId : undefined}
          aria-label={label === undefined ? undefined : `${copy.message} ${label}`}
          className={updateBannerClasses}
        >
          <Icon name="info" size={20} />
          <div className={updateBannerTextClasses}>
            <p id={messageId} className={updateBannerMessageClasses}>
              {copy.message}
            </p>
            <p className={updateBannerHintClasses}>{copy.hint}</p>
          </div>
          <Button
            variant="secondary"
            size="md"
            pending={pending}
            onClick={store.reload}
            className={updateBannerButtonClasses}
          >
            {pending ? copy.reloading : copy.reload}
          </Button>
        </section>
      )}
    </div>
  );
}
