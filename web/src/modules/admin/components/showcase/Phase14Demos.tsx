// SPEC-GAP: UpdateBanner
// SPEC-GAP: OfflineCard
// The Phase 14 demos of the Component Showcase (UI-SPEC Visual Review "Component Showcase additions"; plans 14-23 and
// 14-24), in the Feedback section: the W2 update banner shown and pending, in Blush and Espresso, and at a 320px phone's
// width; the W3 offline card at rest, pending and after a failed retry, in Blush. Each banner demo has its own demo store
// that never registers a worker, and each card holds its own demo state, never the real loader. A press on Reload or Try
// Again only shows the pending state.
import clsx from 'clsx';
import { useState } from 'react';
import { AuthHeadingLevelContext } from '@/modules/admin/components/authHeadingLevel';
import { OfflineCard } from '@/modules/admin/components/OfflineCard';
import { UpdateBanner } from '@/modules/admin/components/UpdateBanner';
import { DemoCase } from '@/modules/admin/components/showcase/Phase5Demos';
import {
  frameClasses,
  phoneWidthFrameClasses,
  staffStackClasses,
} from '@/modules/admin/components/showcase/showcase.recipe';
import { createAppUpdateStore } from '@/modules/admin/hooks/useAppUpdate';

const noop = (): undefined => undefined;

interface BannerDemoProps {
  theme: 'light' | 'dark';
  /** Makes this copy's region name unique on the page. */
  label: string;
  pending?: boolean;
  phone?: boolean;
}

function BannerDemo({ theme, label, pending = false, phone = false }: BannerDemoProps) {
  const [store] = useState(() => createAppUpdateStore({ reloadPage: noop, initial: { waiting: true, pending } }));
  return (
    <div data-theme={theme} className={clsx(frameClasses, phone && phoneWidthFrameClasses)}>
      <UpdateBanner store={store} label={label} />
    </div>
  );
}

interface OfflineDemoProps {
  pending?: boolean;
  failed?: boolean;
}

/** The W3 card in Blush, its title an h2 under the showcase page's h1, with no focus move. */
function OfflineDemo({ pending = false, failed = false }: OfflineDemoProps) {
  const [pressed, setPressed] = useState(false);
  return (
    <div data-theme="light" className={frameClasses}>
      <AuthHeadingLevelContext.Provider value="h2">
        <OfflineCard
          pending={pending || pressed}
          failed={failed}
          focusHeading={false}
          onTryAgain={() => {
            setPressed(true);
          }}
        />
      </AuthHeadingLevelContext.Provider>
    </div>
  );
}

/** Every Phase 14 demo, one case under another. */
export function Phase14Demos() {
  return (
    <div className={staffStackClasses}>
      <DemoCase id="update-banner-blush">
        <BannerDemo theme="light" label="Blush demo" />
      </DemoCase>
      <DemoCase id="update-banner-espresso">
        <BannerDemo theme="dark" label="Espresso demo" />
      </DemoCase>
      <DemoCase id="update-banner-pending-blush">
        <BannerDemo theme="light" label="Pending Blush demo" pending />
      </DemoCase>
      <DemoCase id="update-banner-pending-espresso">
        <BannerDemo theme="dark" label="Pending Espresso demo" pending />
      </DemoCase>
      <DemoCase id="update-banner-320">
        <BannerDemo theme="light" label="320px demo" phone />
      </DemoCase>
      <DemoCase id="offline-card-rest">
        <OfflineDemo />
      </DemoCase>
      <DemoCase id="offline-card-pending">
        <OfflineDemo pending />
      </DemoCase>
      <DemoCase id="offline-card-retry-failed">
        <OfflineDemo failed />
      </DemoCase>
    </div>
  );
}
