// The staff app's head tags on client-side entry and exit (PERF-06; 14 D-12, D-33). The server writes the four tags only
// into a page it serves under /admin; a visitor who reaches the portal by a client-side move from a public page gets them
// here, and loses them again on the way back.
import { renderHook } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { useAdminHeadTags } from './useAdminHeadTags';

const SELECTORS = [
  'link[rel="manifest"][href="/manifest.webmanifest"]',
  'meta[name="theme-color"][content="#572e2b"]',
  'link[rel="apple-touch-icon"][href="/pwa/apple-touch-icon-180.png"]',
  'meta[name="apple-mobile-web-app-title"][content="CSPS Admin"]',
] as const;

/** How many of the four tags the head holds. */
function tagCount(): number {
  return SELECTORS.filter((selector) => document.head.querySelector(selector) !== null).length;
}

/** Puts tags in the head the way the server's page would have them. */
function addToHead(...tags: readonly (readonly [string, Readonly<Record<string, string>>])[]): void {
  for (const [name, attributes] of tags) {
    const element = document.createElement(name);
    for (const [key, value] of Object.entries(attributes)) {
      element.setAttribute(key, value);
    }
    document.head.append(element);
  }
}

const SERVER_TAGS = [
  ['link', { rel: 'manifest', href: '/manifest.webmanifest' }],
  ['meta', { name: 'theme-color', content: '#572e2b' }],
  ['link', { rel: 'apple-touch-icon', href: '/pwa/apple-touch-icon-180.png' }],
  ['meta', { name: 'apple-mobile-web-app-title', content: 'CSPS Admin' }],
] as const;

afterEach(() => {
  document.head.replaceChildren();
});

describe('useAdminHeadTags', () => {
  it('adds the four tags to a head that has none, and removes those four on unmount', () => {
    addToHead(['title', {}]);
    const { unmount } = renderHook(() => {
      useAdminHeadTags();
    });
    expect(tagCount()).toBe(4);
    expect(document.head.querySelector('title')).not.toBeNull();
    unmount();
    expect(tagCount()).toBe(0);
    expect(document.head.querySelector('title')).not.toBeNull();
  });

  it('adds nothing to a head the server already wrote them to, and removes those too on unmount (14 D-105)', () => {
    addToHead(['title', {}], ...SERVER_TAGS);
    const { unmount } = renderHook(() => {
      useAdminHeadTags();
    });
    expect(document.head.children).toHaveLength(5);
    unmount();
    expect(tagCount()).toBe(0);
    expect(document.head.children).toHaveLength(1);
    expect(document.head.querySelector('title')).not.toBeNull();
  });

  it('adds only the missing tags, and removes all four on unmount', () => {
    addToHead(['meta', { name: 'theme-color', content: '#572e2b' }]);
    const { unmount } = renderHook(() => {
      useAdminHeadTags();
    });
    expect(document.head.children).toHaveLength(4);
    unmount();
    expect(document.head.children).toHaveLength(0);
  });

  it('removes nothing that is not one of the four staff tags', () => {
    addToHead(['meta', { name: 'description', content: 'Jerseys' }], ['link', { rel: 'icon', href: '/mark.svg' }]);
    const { unmount } = renderHook(() => {
      useAdminHeadTags();
    });
    unmount();
    expect(document.head.children).toHaveLength(2);
  });

  it('keeps the tags while another staff layout is still mounted, whatever the order of a layout swap', () => {
    addToHead(...SERVER_TAGS);
    const first = renderHook(() => {
      useAdminHeadTags();
    });
    const second = renderHook(() => {
      useAdminHeadTags();
    });
    first.unmount();
    expect(tagCount()).toBe(4);
    second.unmount();
    expect(tagCount()).toBe(0);
  });

  it('leaves no tag behind after a remount (a layout swap)', () => {
    const first = renderHook(() => {
      useAdminHeadTags();
    });
    first.unmount();
    const second = renderHook(() => {
      useAdminHeadTags();
    });
    expect(tagCount()).toBe(4);
    expect(document.head.children).toHaveLength(4);
    second.unmount();
    expect(document.head.children).toHaveLength(0);
  });
});
