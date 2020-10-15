importScripts('https://storage.googleapis.com/workbox-cdn/releases/5.1.2/workbox-sw.js');

workbox.setConfig({ debug: false })

/* skip waiting and install new worker instantly. Testing this, if problems with lazy loading or similar appear, remove this function */
workbox.core.skipWaiting();

var cache_styles = 'v1.338:css-cache';
var cache_scripts = 'v1.338:scripts-cache';
var cache_images = 'v9.02:image-cache';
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


workbox.routing.registerRoute(
    // Cache style resources, i.e. CSS files.
    ({ request }) => request.destination === 'style',
    // Use cache but update in the background.
    new workbox.strategies.StaleWhileRevalidate({
        // Use a custom cache name.
        cacheName: cache_styles,
    })
);

workbox.routing.registerRoute(
    // Cache scripts
    ({ request }) => request.destination === 'script',
    // Use cache but update in the background.
    new workbox.strategies.StaleWhileRevalidate({
        // Use a custom cache name.
        cacheName: cache_scripts,
    })
);

workbox.routing.registerRoute(
    // Cache image files.
    ({ request }) => request.destination === 'image',
    // Use the cache if it's available.
    new workbox.strategies.CacheFirst({
        // Use a custom cache name.
        cacheName: cache_images,
        plugins: [
            new workbox.expiration.ExpirationPlugin({
                // Cache 50 images.
                maxEntries: 50,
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





//var cachePriorityHigh = 'v1.338:static'; // this version MUST match versions in site.master.vb and in this file under cachePriorityHigh mergeresources list
//var cachePriorityLow = 'v9.02:static';

//// during the install phase you usually want to cache static assets
//self.addEventListener('install', function(e) {
//    // once the SW is installed, go ahead and fetch the resources to make this work offline
//    e.waitUntil(
//        caches.open(cachePriorityHigh).then(function(cache) {
//            return cache.addAll([
//                './mergeResource.ashx?type=1&v=1.338',
//                './mergeResource.ashx?type=2&v=1.338',
//                './mergeResource.ashx?type=3&v=1.338',
//                './mergeResource.ashx?type=4&v=1.338',
//                './Content/icons/icons.svg'
//            ]).then(function() {
//                self.skipWaiting();
//            });
//        })
//    );
//    e.waitUntil(
//        caches.open(cachePriorityLow).then(function (cache) {
//            return cache.addAll([
//                './Scripts/head.min.js',
//                './Scripts/jquery-2.2.4.min.js',
//                './Scripts/jquery.qtip.min.js',
//                './Scripts/Sortable.min.js',
//                './Scripts/sticky.min.js',
//                './Scripts/smooth-scrollbar.js',
//                './Scripts/tiny-date-picker.min.js',
//                './Scripts/tiny-date-picker.min.css',
//                './Scripts/select2/select2.min.js',
//                './Scripts/select2/select2.min.css',
//                './Scripts/textMask/vanillaTextMask.js',
//                './Scripts/textMask/createNumberMask.js',
//                './Content/animate.css',
//            ]).then(function () {
//                self.skipWaiting();
//            });
//        })
//    );
//});

//self.addEventListener('activate', event => {
//    var cacheKeeplist = [cachePriorityLow, cachePriorityHigh];;
//    event.waitUntil(
//        caches.keys().then(keyList => {
//            return Promise.all(keyList.map(key => {
//                if (cacheKeeplist.indexOf(key) === -1) {
//                    return caches.delete(key);
//                }
//            }));
//        })
//            .then(self.clients.claim())); //this line is important in some contexts
//});

//// when the browser fetches a url
//self.addEventListener('fetch', function (event) {
//    // either respond with the cached object or go ahead and fetch the actual url
//    event.respondWith(
//        caches.match(event.request).then(function(response) {
//            if (response) {
//                // retrieve from cache
//                return response;
//            }
//            // fetch as normal
//            return fetch(event.request);
//        })
//    );
//});