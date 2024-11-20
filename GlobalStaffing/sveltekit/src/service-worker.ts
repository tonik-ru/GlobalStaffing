/// <reference types="@sveltejs/kit" />
// /// <reference no-default-lib="true"/>
// /// <reference lib="esnext" />
// /// <reference lib="webworker" />
declare const self: ServiceWorkerGlobalScope;
import { build, files, version } from '$service-worker';

// Create a unique cache name for this deployment
const CACHE = `cache-${version}`;
const ASSETS = [
	...build, // the app itself
	...files // everything in `static`
];

// const filteredASSETS = ASSETS.filter((entry: any) => {
// 	if (entry.startsWith('/node_modules/')) {
// 		return false;
// 	}
// 	return true;
// });

let storedVersion: string | null = null;

self.addEventListener('install', (event: any) => {
	// Create a new cache and add all files to it
	async function addFilesToCache() {
		const cache = await caches.open(CACHE);
		// await cache.addAll(ASSETS);
		await filesUpdate(cache);
	}
	// self.skipWaiting();
	event.waitUntil(addFilesToCache());
});

const filesUpdate = (cache:Cache) => {
    const stack:any[] = [];
    ASSETS.forEach(file => stack.push(
        cache.add(file).catch(_=>console.error(`can't load ${file} to cache`))
    ));
    return Promise.all(stack);
};

self.addEventListener('error', function (e) {
	console.log(e.filename, e.lineno, e.colno, e.message);
});

self.addEventListener('message', (event) => {
	if (event.data === 'SKIP_WAITING') {
		self.skipWaiting();
	} else if (event.data.type === 'STORE_VERSION') {
		storedVersion = event.data.version;
	} else if (event.data.type === 'GET_VERSION') {
		event.source?.postMessage({
			type: 'VERSION_INFO',
			version: storedVersion
		});
	}
});

self.addEventListener('activate', (event: any) => {
	// Remove previous cached data from disk
	async function deleteOldCaches() {
		for (const key of await caches.keys()) {
			if (key !== CACHE) await caches.delete(key);
		}
	}

	event.waitUntil(deleteOldCaches());
});

self.addEventListener('fetch', (event: any) => {
	// ignore POST requests etc
	if (event.request.method !== 'GET') return;

	async function respond() {
		const url = new URL(event.request.url);
		const cache = await caches.open(CACHE);
		// `build`/`files` can always be served from the cache
		if (ASSETS.includes(url.pathname)) {
			const aw = await cache.match(event.request);
			if (aw) {
				return cache.match(event.request);
			}
		}

		// for everything else, try the network first, but
		// fall back to the cache if we're offline
		try {
			if (!event.request.url.startsWith('http')) {
				return;
				//skip request
			}
			const response = await fetch(event.request);

			if (response.status === 200) {
				cache.put(event.request, response.clone());
			}

			return response;
		} catch {
			return cache.match(event.request);
		}
	}

	event.respondWith(respond());
});
