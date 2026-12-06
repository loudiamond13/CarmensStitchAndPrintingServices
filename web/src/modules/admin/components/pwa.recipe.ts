// SPEC-GAP: UpdateBanner
// The staff app looks (UI-SPEC W2 Spacing and Color). Every string in this file is a class list (the class gate reads them all).
import { tw } from '@/ui/tw';

/**
 * The W2 strip: the `bannerClasses` geometry (flex, 12px gap, 12px top and bottom, 14px/20px) in the info tone, full width
 * with a 1px bottom border of `--info` mixed 40% into transparent, sides 32px (24px on tablets, 16px on phones) so the
 * text lines up with the page head. The icon takes `--info`; the text sets its own `--ink`.
 */
export const updateBannerClasses = tw(
  'flex animate-csp-fade items-center gap-3 border-b border-[color-mix(in_srgb,var(--info)_40%,transparent)] bg-info-soft px-8 py-3 text-[14px] leading-5 text-info motion-reduce:animate-none pg-phone:px-4 pg-tablet:px-6',
);

/** The message and the hint take the free width and wrap anywhere, so Reload stays on the row at 320px. */
export const updateBannerTextClasses = tw('min-w-0 flex-1 wrap-anywhere');

/** The message: Label 14/20 600 in `--ink`. */
export const updateBannerMessageClasses = tw('m-0 font-semibold text-ink');

/** The save hint: Small 14/20 400 in `--ink`. */
export const updateBannerHintClasses = tw('m-0 text-ink');

/** Reload keeps its width at the end of the row, 16px after the text (the row's 12px gap plus 4px). */
export const updateBannerButtonClasses = tw('ml-1 shrink-0');

// SPEC-GAP: OfflineCard
/** The W3 page root: Blush, the full window, a column the auth frame fills (the sign-in page's own look). */
export const offlineScreenClasses = tw('flex flex-col');

/** The W3 status line: Small 14/20 400 in `--ink-muted`, empty until a retry fails. */
export const offlineStatusClasses = tw('m-0 text-[14px] leading-5 wrap-anywhere text-ink-muted');
