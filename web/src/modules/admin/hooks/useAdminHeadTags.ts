// The staff app's install tags in the document head (PERF-06; 14 D-12, D-33): the manifest link, the theme colour, the Apple
// icon and the app title. The server writes them into a page it serves under /admin (PublicHeadWriter.AppendAdminAppTags),
// and public pages never carry them. A person who moves from a public page into the portal without a page load needs them
// added here, and a public page must not keep them afterwards. Tags the server wrote stay as they are; only the tags
// this hook added are removed. The elements are made with createElement, so no inline script or style is involved.
import { useEffect } from 'react';

interface HeadTag {
  readonly name: 'link' | 'meta';
  readonly attributes: Readonly<Record<string, string>>;
  /** Finds a tag of the same kind that is already in the head. */
  readonly existing: string;
}

/** The exact tags of PublicHeadWriter.AppendAdminAppTags. */
const ADMIN_TAGS: readonly HeadTag[] = [
  { name: 'link', attributes: { rel: 'manifest', href: '/manifest.webmanifest' }, existing: 'link[rel="manifest"]' },
  { name: 'meta', attributes: { name: 'theme-color', content: '#572e2b' }, existing: 'meta[name="theme-color"]' },
  {
    name: 'link',
    attributes: { rel: 'apple-touch-icon', href: '/pwa/apple-touch-icon-180.png' },
    existing: 'link[rel="apple-touch-icon"]',
  },
  {
    name: 'meta',
    attributes: { name: 'apple-mobile-web-app-title', content: 'CSPS Admin' },
    existing: 'meta[name="apple-mobile-web-app-title"]',
  },
];

/** Marks the tags this hook added, so the page can tell them from the server's. */
const ADDED_MARK = 'data-csps-admin-tag';

export function useAdminHeadTags(): void {
  useEffect(() => {
    const added: Element[] = [];
    for (const tag of ADMIN_TAGS) {
      if (document.head.querySelector(tag.existing) !== null) {
        continue;
      }
      const element = document.createElement(tag.name);
      for (const [attribute, value] of Object.entries(tag.attributes)) {
        element.setAttribute(attribute, value);
      }
      element.setAttribute(ADDED_MARK, '');
      document.head.append(element);
      added.push(element);
    }
    return () => {
      for (const element of added) {
        element.remove();
      }
    };
  }, []);
}
