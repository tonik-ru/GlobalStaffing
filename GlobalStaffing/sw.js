var cachePriorityHigh = 'v1.335:static'; // this version MUST match versions in site.master.vb and in this file under cachePriorityHigh mergeresources list
var cachePriorityLow = 'v9.02:static';

// during the install phase you usually want to cache static assets
self.addEventListener('install', function(e) {
    // once the SW is installed, go ahead and fetch the resources to make this work offline
    e.waitUntil(
        caches.open(cachePriorityHigh).then(function(cache) {
            return cache.addAll([
                './mergeResource.ashx?type=1&v=1.335',
                './mergeResource.ashx?type=2&v=1.335',
                './mergeResource.ashx?type=3&v=1.335',
                './mergeResource.ashx?type=4&v=1.335',
                './Content/icons/icons.svg',
            ]).then(function() {
                self.skipWaiting();
            });
        })
    );
    e.waitUntil(
        caches.open(cachePriorityLow).then(function (cache) {
            return cache.addAll([
                './Scripts/head.min.js',
                './Scripts/jquery-2.2.4.min.js',
                './Scripts/jquery.qtip.min.js',
                './Scripts/Sortable.min.js',
                './Scripts/sticky.min.js',
                './Scripts/smooth-scrollbar.js',
                './Scripts/tiny-date-picker.min.js',
                './Scripts/tiny-date-picker.min.css',
                './Scripts/select2/select2.min.js',
                './Scripts/select2/select2.min.css',
                './Scripts/textMask/vanillaTextMask.js',
                './Scripts/textMask/createNumberMask.js',
                './Content/animate.css',
            ]).then(function () {
                self.skipWaiting();
            });
        })
    );
});

self.addEventListener('activate', event => {
    var cacheKeeplist = [cachePriorityLow, cachePriorityHigh];;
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

// when the browser fetches a url
self.addEventListener('fetch', function(event) {
    // either respond with the cached object or go ahead and fetch the actual url
    event.respondWith(
        caches.match(event.request).then(function(response) {
            if (response) {
                // retrieve from cache
                return response;
            }
            // fetch as normal
            return fetch(event.request);
        })
    );
});