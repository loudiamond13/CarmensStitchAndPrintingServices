// CSPS fixture service worker: a stand-in so tests can check how the host serves /sw.js. It is never run.
self.addEventListener('install', () => undefined);
