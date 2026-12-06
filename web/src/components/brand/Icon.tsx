// The spec Icon (App. D.3) as a thin wrapper over lucide-react (D-10, D-34). The svg keeps the App. D.3 wrapper:
// width and height = size, viewBox 0 0 24 24, fill none, stroke currentColor, stroke width 2, round caps and joins
// (lucide's defaults), and the .csp-icon look as utilities (D-33).
// SPEC-DEVIATION: D-10 lucide-react wrapper; lucide adds its own `lucide lucide-<name>` classes (accepted, D-28).
// SPEC-DEVIATION: D-33 props are explicit (no spread of other svg props), so callers cannot restyle the primitive;
// `className` stays for the context colour a src/components parent passes to an icon it renders itself.
import clsx from 'clsx';
import { createElement } from 'react';
import { tw } from '@/ui/tw';
import { findIcon, type IconName } from './icons';

export interface IconProps {
  name: IconName;
  size?: number;
  strokeWidth?: number;
  /** Names the icon (role img). Without it the icon is decorative and hidden from assistive technology. */
  label?: string;
  className?: string;
}

/** The .csp-icon look (App. B): `flex: none; display: inline-block; vertical-align: middle`. */
const iconClasses = tw('inline-block flex-none align-middle');

export function Icon({ name, size = 20, strokeWidth = 2, label, className }: IconProps) {
  // As App. D.3: an empty label counts as no label, so the icon is hidden rather than an unnamed image.
  const named = label !== undefined && label !== '';
  const Drawing = findIcon(name);
  if (Drawing === undefined) {
    // A staff-only icon before the staff set loaded (production only): an empty box keeps the layout and the label (14 D-130).
    return (
      <svg
        width={size}
        height={size}
        className={clsx(iconClasses, className)}
        aria-hidden={named ? undefined : true}
        role={named ? 'img' : undefined}
        aria-label={named ? label : undefined}
      />
    );
  }
  // findIcon returns one fixed drawing per name, defined once at module level, so nothing is created during render.
  return createElement(Drawing, {
    width: size,
    height: size,
    strokeWidth,
    className: clsx(iconClasses, className),
    'aria-hidden': named ? undefined : true,
    role: named ? 'img' : undefined,
    'aria-label': label,
  });
}
