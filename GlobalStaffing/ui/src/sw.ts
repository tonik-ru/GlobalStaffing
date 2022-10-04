import { cacheNames, clientsClaim } from 'workbox-core'
import { cleanupOutdatedCaches, createHandlerBoundToURL, precacheAndRoute } from 'workbox-precaching'
import { NavigationRoute, registerRoute } from 'workbox-routing'
import { ExpirationPlugin } from 'workbox-expiration'
import { NetworkFirst } from 'workbox-strategies'

declare let self: ServiceWorkerGlobalScope

const cacheName = cacheNames.runtime

// self.__WB_MANIFEST is default injection point
precacheAndRoute(self.__WB_MANIFEST);

// clean old assets
cleanupOutdatedCaches();

// to allow work offline
registerRoute(new NavigationRoute(new NetworkFirst({cacheName, plugins: [new ExpirationPlugin({
  maxEntries: 500,
  maxAgeSeconds: 2592000,
  purgeOnQuotaError: true,
  matchOptions: {
    ignoreVary: true,
  }
})]})));