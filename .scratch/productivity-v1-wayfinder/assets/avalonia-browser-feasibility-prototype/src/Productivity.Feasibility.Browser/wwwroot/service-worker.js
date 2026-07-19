const CACHE_VERSION = 'productivity-avalonia-feasibility-v3';

self.addEventListener('install', event => {
  event.waitUntil((async () => {
    const manifest = await fetch('./probe-assets.json', { cache: 'no-store' });
    if (!manifest.ok) throw new Error(`Asset manifest failed: ${manifest.status}`);
    const assets = await manifest.json();
    const cache = await caches.open(CACHE_VERSION);
    await cache.addAll(assets);
  })());
});

self.addEventListener('activate', event => {
  event.waitUntil((async () => {
    const names = await caches.keys();
    await Promise.all(names.filter(name => name !== CACHE_VERSION).map(name => caches.delete(name)));
    await clients.claim();
  })());
});

self.addEventListener('message', event => {
  if (event.data?.type === 'SKIP_WAITING') self.skipWaiting();
});

self.addEventListener('fetch', event => {
  const requestUrl = new URL(event.request.url);
  if (event.request.method !== 'GET' || requestUrl.origin !== self.location.origin || requestUrl.pathname.startsWith('/probeHub')) return;
  event.respondWith((async () => {
    const cached = await caches.match(event.request, { ignoreSearch: true });
    if (cached) return cached;
    const response = await fetch(event.request);
    if (response.ok) {
      const cache = await caches.open(CACHE_VERSION);
      await cache.put(event.request, response.clone());
    }
    return response;
  })());
});
