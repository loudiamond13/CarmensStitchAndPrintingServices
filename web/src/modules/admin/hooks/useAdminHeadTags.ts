// The staff app's install tags in the document head (PERF-06; 14 D-12, D-33): the manifest link, the theme colour, the Apple
// icon and the app title. The server writes them into a page it serves under /admin (PublicHeadWriter.AppendAdminAppTags),
// and public pages never carry them. A person who moves from a public page into the portal without a page load gets them
// added here. When the last staff layout leaves, all four are removed, the server's ones too (14 D-105), and the next staff
// layout adds them back. The elements are made with createElement, so no inline script or style is involved.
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

/** Matches only the exact staff tag, so no other head tag is ever removed. */
const exactSelector = (tag: HeadTag): string =>
  `${tag.name}${Object.entries(tag.attributes)
    .map(([attribute, value]) => `[${attribute}="${value}"]`)
    .join('')}`;

/** How many staff layouts are mounted. Both layouts call the hook, and in a layout swap the new one may mount first. */
let mounted = 0;

export function useAdminHeadTags(): void {
  useEffect(() => {
    mounted += 1;
    for (const tag of ADMIN_TAGS) {
      if (document.head.querySelector(tag.existing) !== null) {
        continue;
      }
      const element = document.createElement(tag.name);
      for (const [attribute, value] of Object.entries(tag.attributes)) {
        element.setAttribute(attribute, value);
      }
      document.head.append(element);
    }
    return () => {
      mounted -= 1;
      if (mounted > 0) {
        return;
      }
      for (const tag of ADMIN_TAGS) {
        for (const element of document.head.querySelectorAll(exactSelector(tag))) {
          element.remove();
        }
      }
    };
  }, []);
}
