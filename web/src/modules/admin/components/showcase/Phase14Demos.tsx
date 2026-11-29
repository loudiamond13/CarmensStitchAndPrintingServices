// SPEC-GAP: UpdateBanner
// The Phase 14 demos of the Component Showcase (UI-SPEC Visual Review "Component Showcase additions"; plan 14-23), in the
// Feedback section: the W2 update banner shown and pending, in Blush and Espresso, and at a 320px phone's width. Each
// demo has its own demo store that never registers a worker; a press on Reload only shows the pending state.
import clsx from 'clsx';
import { useState } from 'react';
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
    </div>
  );
}
