// useNavigate that fades the page change when it can (PERF-07, 14 D-33). For a navigation started in code (sign-in steps,
// sign out, the header button) it adds `viewTransition` only when motion is allowed and the browser can fade (14 D-48).
// A history step such as navigate(-1) passes through unchanged, because Back and Forward never fade. URL-state changes on
// the same page stay on plain useNavigate.
import { useCallback } from 'react';
import { type NavigateFunction, type NavigateOptions, type To, useNavigate } from 'react-router';
import { canStartViewTransition, usePrefersReducedMotion } from './usePrefersReducedMotion';

export function useTransitionNavigate(): NavigateFunction {
  const navigate = useNavigate();
  const reduce = usePrefersReducedMotion();
  const fade = useCallback(
    (to: To | number, options?: NavigateOptions): void | Promise<void> => {
      if (typeof to === 'number') {
        return navigate(to);
      }
      if (reduce || !canStartViewTransition()) {
        return navigate(to, options);
      }
      return navigate(to, { viewTransition: true, ...options });
    },
    [navigate, reduce],
  );
  return fade;
}
