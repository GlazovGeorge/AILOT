const CACHE_NAME = 'ailot-v1';
const OFFLINE_PAGES = [
  '/Test/Mobile',
  '/Test/CustomerDashboard',
  '/manifest.webmanifest',
  '/img/icons.svg',
  '/favicon.ico'
];

self.addEventListener('install', (event) => {
  event.waitUntil(
    caches.open(CACHE_NAME)
      .then((cache) => cache.addAll(OFFLINE_PAGES))
      .then(() => self.skipWaiting())
      .catch(() => self.skipWaiting())
  );
});

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches.keys()
      .then((keys) => Promise.all(keys.filter((key) => key !== CACHE_NAME).map((key) => caches.delete(key))))
      .then(() => self.clients.claim())
  );
});

self.addEventListener('fetch', (event) => {
  if (event.request.method !== 'GET') {
    return;
  }

  event.respondWith(
    caches.match(event.request).then((cached) => {
      if (cached) {
        return cached;
      }

      return fetch(event.request).then((response) => {
        const copy = response.clone();
        caches.open(CACHE_NAME).then((cache) => cache.put(event.request, copy)).catch(() => {});
        return response;
      }).catch(() => caches.match('/Test/Mobile'));
    })
  );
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
      badge: '/favicon.ico'
    })
  );
});
