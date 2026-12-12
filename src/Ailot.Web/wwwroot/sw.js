// AILOT service worker: static assets are cached, navigations are network-first.
// Login, console and cabinet pages are never cached: the HTML carries an antiforgery token and the
// account content is private, so a cached page would give a stale token (400 on submit) and leak data
// between sessions. Offline navigation falls back to the static offline page.
const CACHE_NAME = 'ailot-v3';
const OFFLINE_URL = '/offline.html';
const STATIC_ASSETS = [
  OFFLINE_URL,
  '/manifest.webmanifest',
  '/img/icons.svg',
  '/img/ailot-mark.svg',
  '/favicon.ico',
  '/css/site.css',
  '/css/ailot-system.css',
  '/css/modern.css',
  '/css/home-next.css'
];

const PRIVATE_PREFIXES = ['/account', '/console', '/cabinet', '/test', '/login', '/logout', '/health', '/api'];

self.addEventListener('install', (event) => {
  event.waitUntil(
    caches.open(CACHE_NAME)
      .then((cache) => cache.addAll(STATIC_ASSETS))
      .then(() => self.skipWaiting())
      .catch(() => self.skipWaiting())
  );
});

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches.keys()
      .then((keys) => Promise.all(keys.filter((key) => key.startsWith('ailot-') && key !== CACHE_NAME).map((key) => caches.delete(key))))
      .then(() => self.clients.claim())
  );
});

function isPrivate(path) {
  const normalized = path.toLowerCase();
  return PRIVATE_PREFIXES.some((prefix) => normalized === prefix || normalized.startsWith(prefix + '/'));
}

function isStaticAsset(request, url) {
  if (url.origin !== self.location.origin) {
    return false;
  }

  if (url.pathname === '/sw.js' || url.pathname === OFFLINE_URL || url.pathname === '/manifest.webmanifest') {
    return false;
  }

  return ['style', 'script', 'image', 'font'].includes(request.destination)
    || /\.(css|js|png|jpg|jpeg|webp|svg|ico|woff2?)$/i.test(url.pathname);
}

self.addEventListener('fetch', (event) => {
  const request = event.request;
  if (request.method !== 'GET') {
    return;
  }

  const url = new URL(request.url);
  if (url.origin !== self.location.origin || isPrivate(url.pathname)) {
    return;
  }

  if (request.mode === 'navigate') {
    event.respondWith(
      fetch(request).catch(() => caches.match(OFFLINE_URL))
    );
    return;
  }

  if (isStaticAsset(request, url)) {
    event.respondWith(
      caches.match(request).then((cached) => {
        if (cached) {
          return cached;
        }

        return fetch(request).then((response) => {
          if (response.ok) {
            const copy = response.clone();
            caches.open(CACHE_NAME).then((cache) => cache.put(request, copy)).catch(() => {});
          }

          return response;
        });
      })
    );
  }
});

self.addEventListener('push', (event) => {
  let payload = { title: 'AILOT', body: 'Новое уведомление платформы' };
  try {
    if (event.data) {
      payload = event.data.json();
    }
  } catch (error) {
    payload.body = event.data ? event.data.text() : payload.body;
  }

  event.waitUntil(
    self.registration.showNotification(payload.title, {
      body: payload.body,
      icon: '/img/icons.svg',
      badge: '/favicon.ico',
      data: { url: '/' }
    })
  );
});

self.addEventListener('notificationclick', (event) => {
  event.notification.close();
  event.waitUntil(
    self.clients.matchAll({ type: 'window', includeUncontrolled: true }).then((clients) => {
      for (const client of clients) {
        if ('focus' in client) {
          return client.focus();
        }
      }

      return self.clients.openWindow(event.notification.data && event.notification.data.url
        ? event.notification.data.url
        : '/');
    })
  );
});
