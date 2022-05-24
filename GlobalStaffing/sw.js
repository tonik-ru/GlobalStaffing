importScripts('https://storage.googleapis.com/workbox-cdn/releases/5.1.2/workbox-sw.js');

workbox.setConfig({ debug: false })

/* skip waiting and install new worker instantly. Testing this, if problems with lazy loading or similar appear, remove this function */
workbox.core.skipWaiting();

var cacheVersion = '121177';
var cache_styles = 'v' + cacheVersion + ':css-cache';
var cache_scripts = 'v' + cacheVersion + ':scripts-cache';
var cache_images = 'v9.10:image-cache';
var cache_googlefs = 'v1.100:google-fonts-stylesheets';
var cache_googlewf = 'v1.100:google-fonts-webfonts';

/* remove old caches */
self.addEventListener('activate', event => {
    var cacheKeeplist = [cache_styles, cache_scripts, cache_images, cache_googlefs, cache_googlewf];
    event.waitUntil(
        caches.keys().then(keyList => {
            return Promise.all(keyList.map(key => {
                if (cacheKeeplist.indexOf(key) === -1) {
                    return caches.delete(key);
                }
            }));
        })
            .then(self.clients.claim())); //this line is important in some contexts
});


// Cache style resources, i.e. CSS files.
workbox.routing.registerRoute(
    ({ request }) => request.destination === 'style',
    // Use cache but update in the background.
    new workbox.strategies.StaleWhileRevalidate({
        // Use a custom cache name.
        cacheName: cache_styles,
    })
);


// Cache scripts
workbox.routing.registerRoute(
    ({ request }) => request.destination === 'script',
    // Use cache but update in the background.
    new workbox.strategies.StaleWhileRevalidate({
        // Use a custom cache name.
        cacheName: cache_scripts,
    })
);

// Cache image files.
workbox.routing.registerRoute(
    ({ request }) => request.destination === 'image',
    // Use the cache if it's available.
    new workbox.strategies.CacheFirst({
        // Use a custom cache name.
        cacheName: cache_images,
        plugins: [
            new workbox.expiration.ExpirationPlugin({
                // Cache 70 images.
                maxEntries: 70,
                // Cache for a maximum of a week.
                maxAgeSeconds: 7 * 24 * 60 * 60,
            })
        ],
    })
);

// Cache the Google Fonts stylesheets with a stale-while-revalidate strategy.
workbox.routing.registerRoute(
    ({ url }) => url.origin === 'https://fonts.googleapis.com',
    new workbox.strategies.StaleWhileRevalidate({
        cacheName: cache_googlefs,
    })
);
// Cache the underlying font files with a cache-first strategy for 1 year.
workbox.routing.registerRoute(
    ({ url }) => url.origin === 'https://fonts.gstatic.com',
    new workbox.strategies.CacheFirst({
        cacheName: cache_googlewf,
        plugins: [
            new workbox.cacheableResponse.CacheableResponsePlugin({
                statuses: [0, 200],
            }),
            new workbox.expiration.ExpirationPlugin({
                maxAgeSeconds: 60 * 60 * 24 * 365,
                maxEntries: 30,
            }),
        ],
    })
);

/* Background Sync */
const bgSyncPlugin = new workbox.backgroundSync.BackgroundSyncPlugin  ('BBA-background-sync', {
    maxRetentionTime: 24 * 60 // Retry for max of 24 Hours (specified in minutes)
});
workbox.routing.registerRoute(
    /\/api\/.*\/*.json/,
    new workbox.strategies.NetworkOnly({
        plugins: [bgSyncPlugin]
    }),
    'POST'
);

/* PRECACHE */
workbox.precaching.precacheAndRoute([
    { url: '/ui/public/content/icons/arrow-down.svg', revision: cacheVersion },
    { url: '/ui/public/content/icons/arrow-down-white.svg', revision: cacheVersion },
    { url: '/ui/public/content/icons/search-find.svg', revision: cacheVersion },
    { url: '/ui/public/content/icons/settings.svg', revision: cacheVersion },
    { url: '/ui/public/content/icons/add-plus.svg', revision: cacheVersion },
    { url: '/ui/public/content/icons/animated-fixed-loader.svg', revision: cacheVersion },
    { url: '/ui/public/content/icons/animated-success.svg', revision: cacheVersion },
    { url: '/ui/public/content/icons/icons.svg', revision: cacheVersion },
    { url: '/ui/public/content/icons/close.svg', revision: cacheVersion },
    { url: '/ui/public/content/icons/close-white.svg', revision: cacheVersion }
]);