// Service Worker do Spell (WebGL). Os arquivos em Build/ têm nome por hash: guardados para sempre.
// O resto (index.html, manifesto) vem da rede primeiro, para pegar a versão nova.
const CACHE = 'spell-webgl-__VERSAO__';

self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', e => e.waitUntil((async () => {
  for (const k of await caches.keys()) if (k !== CACHE) await caches.delete(k);
  await self.clients.claim();
})()));

self.addEventListener('fetch', e => {
  const url = new URL(e.request.url);
  if (e.request.method !== 'GET' || url.origin !== location.origin) return;
  e.respondWith((async () => {
    const cache = await caches.open(CACHE);
    if (url.pathname.includes('/Build/')) {
      const guardado = await cache.match(e.request);
      if (guardado) return guardado;
      const r = await fetch(e.request);
      if (r.ok) cache.put(e.request, r.clone());
      return r;
    }
    try {
      const r = await fetch(e.request);
      if (r.ok) cache.put(e.request, r.clone());
      return r;
    } catch {
      return (await cache.match(e.request)) || Response.error();
    }
  })());
});
