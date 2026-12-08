// The public error banner (UI-SPEC P1 and H1 States). Its own file so the legal pages load it without the loading
// regions in ProductStates.tsx (PERF-01, 14 D-127).
import { buttonClasses } from '@/components/actions/button.recipe';
import { Icon } from '@/components/brand/Icon';
import { bannerStartClasses, bannerTextClasses } from '@/components/states/states.recipe';
import { PUBLIC_COPY } from '../copy';

const { errors } = PUBLIC_COPY.states;

export interface ProductsErrorProps {
  /** Reads the data again. */
  onRetry: () => void;
  /** What could not be loaded, as the banner says it; the product lines by default. */
  title?: string;
}

/** "Couldn't load the product lines." (or the given title) over the reassurance line, with Try Again. */
export function ProductsError({ onRetry, title = errors.products }: ProductsErrorProps) {
  return (
    <div className={bannerStartClasses} role="alert">
      <Icon name="triangle-alert" size={20} />
      <div className={bannerTextClasses}>
        <strong>{title}</strong>
        <span>{errors.body}</span>
      </div>
      <button type="button" className={buttonClasses({ variant: 'secondary', size: 'sm' })} onClick={onRetry}>
        {errors.retry}
      </button>
    </div>
  );
}
