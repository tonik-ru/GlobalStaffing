import { setCacheNameDetails } from 'workbox-core';
import { cleanupOutdatedCaches, createHandlerBoundToURL, precacheAndRoute } from 'workbox-precaching';
import { NavigationRoute, registerRoute } from 'workbox-routing';
import { version } from '../package.json';
import { themeIDByDomain } from './services/misc/themes';

declare let self: ServiceWorkerGlobalScope;
self.__WB_DISABLE_DEV_LOGS = true;

setCacheNameDetails({ prefix: version + '-workbox' });
// setCacheNameDetails({ prefix: 'bba' + '-workbox' });
self.addEventListener('message', (event) => {
	if (event.data && event.data.type === 'SKIP_WAITING') self.skipWaiting();
});

// clean old assets
cleanupOutdatedCaches();

let filteredManifest = [];
const selfManifest = self.__WB_MANIFEST;
const hostname = location.hostname || undefined;
const themeID = themeIDByDomain[hostname] || 1;

if (selfManifest) {
	filteredManifest = selfManifest.filter((entry: any) => {
		if (entry.url.startsWith('assets/') || (entry.url.startsWith('ContentTheme/') && !entry.url.startsWith(`ContentTheme/${themeID}`)) || entry.url.indexOf('@sumsub') > -1) {
			return false;
		}
		return true;
	});
	filteredManifest.map((entry: any) => {
		if (entry.url.endsWith('main.js') || entry.url.endsWith('.html')) {
			entry.revision = version;
		} else {
			entry.revision = null;
		}
	});
}

// self.__WB_MANIFEST is default injection point
precacheAndRoute(filteredManifest);

// to allow work offline
registerRoute(new NavigationRoute(createHandlerBoundToURL('index.html')));
