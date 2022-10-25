import { setCacheNameDetails } from 'workbox-core';
import { cleanupOutdatedCaches, createHandlerBoundToURL, precacheAndRoute } from 'workbox-precaching';
import { NavigationRoute, registerRoute } from 'workbox-routing';
import { version } from '../package.json';

declare let self: ServiceWorkerGlobalScope;
self.__WB_DISABLE_DEV_LOGS = true;

setCacheNameDetails({ prefix: version + '-workbox' });
self.addEventListener('message', (event) => {
	if (event.data && event.data.type === 'SKIP_WAITING') self.skipWaiting();
});

// clean old assets
cleanupOutdatedCaches();

const filteredManifest = self.__WB_MANIFEST.filter((entry: any) => {
	return !entry.url.includes('assets/css/sumsub.css');
});

// self.__WB_MANIFEST is default injection point
precacheAndRoute(filteredManifest);

// to allow work offline
registerRoute(new NavigationRoute(createHandlerBoundToURL('index.html')));
