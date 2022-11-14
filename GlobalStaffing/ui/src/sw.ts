import { setCacheNameDetails } from 'workbox-core';
import { cleanupOutdatedCaches, createHandlerBoundToURL, precacheAndRoute } from 'workbox-precaching';
import { NavigationRoute, registerRoute } from 'workbox-routing';
import { version } from '../package.json';
import { themeIDByDomain } from './services/misc/themes';

declare let self: ServiceWorkerGlobalScope;
self.__WB_DISABLE_DEV_LOGS = true;

setCacheNameDetails({ prefix: version + '-workbox' });
self.addEventListener('message', (event) => {
	if (event.data && event.data.type === 'SKIP_WAITING') self.skipWaiting();
});

// clean old assets
cleanupOutdatedCaches();

const hostname = location.hostname || undefined;
const themeID = themeIDByDomain[hostname] || undefined;
const filteredManifest = self.__WB_MANIFEST.filter((entry: any) => {
	let include = true;
	if (!entry.url.startsWith('assets/')) {
		include = true;
		if (entry.url.startsWith('ContentTheme/')) {
			if (hostname && themeID) {
				if (!entry.url.startsWith(`ContentTheme/${themeID}`)) {
					include = false;
				}
			}
		}
	} else {
		include = false;
	}
	return include;
});
filteredManifest.map((entry: any) => {
	entry.revision = null;
});

// self.__WB_MANIFEST is default injection point
precacheAndRoute(filteredManifest);

// to allow work offline
registerRoute(new NavigationRoute(createHandlerBoundToURL('index.html')));
