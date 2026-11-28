import { renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useTransitionNavigate } from './useTransitionNavigate';
import { allowViewTransitions, forgetViewTransitions } from '@/test/viewTransitionSpy';

// useTransitionNavigate is useNavigate that asks for a page fade when the browser can and motion is allowed (PERF-07, 14 D-33).

const navigate = vi.hoisted(() => vi.fn());

vi.mock('react-router', async (importOriginal) => ({
  ...(await importOriginal<typeof import('react-router')>()),
  useNavigate: () => navigate,
}));

beforeEach(() => {
  navigate.mockReset();
});

afterEach(() => {
  forgetViewTransitions();
  vi.restoreAllMocks();
});

describe('useTransitionNavigate', () => {
  it('asks for a View Transition when the browser can and motion is allowed', () => {
    allowViewTransitions();

    void renderHook(() => useTransitionNavigate()).result.current('/admin/login');

    expect(navigate).toHaveBeenCalledExactlyOnceWith('/admin/login', { viewTransition: true });
  });

  it('keeps the caller options and adds the transition to them', () => {
    allowViewTransitions();

    void renderHook(() => useTransitionNavigate()).result.current('/admin', { replace: true, state: { from: 'x' } });

    expect(navigate).toHaveBeenCalledExactlyOnceWith('/admin', {
      replace: true,
      state: { from: 'x' },
      viewTransition: true,
    });
  });

  it('leaves a viewTransition the caller set as it is', () => {
    allowViewTransitions();

    void renderHook(() => useTransitionNavigate()).result.current('/admin', { viewTransition: false });

    expect(navigate).toHaveBeenCalledExactlyOnceWith('/admin', { viewTransition: false });
  });

  it('adds no transition when the device asks for reduced motion', () => {
    allowViewTransitions();
    vi.spyOn(window, 'matchMedia').mockImplementation(
      (query) => ({ matches: true, media: query, addEventListener: vi.fn(), removeEventListener: vi.fn() }) as never,
    );

    void renderHook(() => useTransitionNavigate()).result.current('/admin/login', { replace: true });

    expect(navigate).toHaveBeenCalledExactlyOnceWith('/admin/login', { replace: true });
  });

  it('adds no transition when the browser has no View Transitions', () => {
    void renderHook(() => useTransitionNavigate()).result.current('/admin/login');

    expect(navigate).toHaveBeenCalledExactlyOnceWith('/admin/login', undefined);
  });

  it('passes a history delta through unchanged, because Back and Forward never fade', () => {
    allowViewTransitions();

    void renderHook(() => useTransitionNavigate()).result.current(-1);

    expect(navigate).toHaveBeenCalledExactlyOnceWith(-1);
  });

  it('keeps one function while nothing changes, so an effect that lists it does not run again', () => {
    allowViewTransitions();

    const { result, rerender } = renderHook(() => useTransitionNavigate());
    const first = result.current;
    rerender();

    expect(result.current).toBe(first);
  });
});
