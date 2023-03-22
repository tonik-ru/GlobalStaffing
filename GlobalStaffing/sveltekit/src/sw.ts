import { setCacheNameDetails } from 'workbox-core';
import { cleanupOutdatedCaches, createHandlerBoundToURL, precacheAndRoute } from 'workbox-precaching';
import { NavigationRoute, registerRoute } from 'workbox-routing';
import { version } from '../package.json';
import { themeIDByDomain } from './services/misc/themes';

// yangqs

declare let self: ServiceWorkerGlobalScope;
// self.__WB_DISABLE_DEV_LOGS = true; 

setCacheNameDetails({ prefix: version + '-workbox' });
// // setCacheNameDetails({ prefix: 'bba' + '-workbox' });
// self.addEventListener('activate', (event) => {
// 	console.log(`sw-activate version:${version}`);
// });
// self.addEventListener('message', (event) => {
// 	console.log(`sw-message version:${version}`);
// 	if (event.data && event.data.type === 'SKIP_WAITING') self.skipWaiting();
// });

// clean old assets
cleanupOutdatedCaches();

let filteredManifest: any[] = [];
const selfManifest = self.__WB_MANIFEST;
const hostname = location.hostname || undefined;
const themeID = hostname && themeIDByDomain[hostname] || 1;

if (selfManifest) {
	filteredManifest = selfManifest.filter((entry: any) => {
		if (entry.url.endsWith('main.js') || entry.url.endsWith('.html')) {
			return true;
		} else {
			return false; // temporary disabled precaching until this is figured out!
		}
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
