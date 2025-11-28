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

// The build version hash - this is unique per deployment and baked into the SW at build time
const SW_BUILD_VERSION = version;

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
	} else if (event.data.type === 'GET_VERSION') {
		// Always respond with the actual build version this SW was compiled with
		// This works for both active and waiting workers
		event.source?.postMessage({
			type: 'VERSION_INFO',
			version: SW_BUILD_VERSION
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

	// Only handle http(s) requests and requests for assets we know about
	const url = new URL(event.request.url);
	if (!event.request.url.startsWith('http') || (!ASSETS.includes(url.pathname) && !url.origin.includes(self.location.origin))) {
		return;
	}

	async function respond() {
		const cache = await caches.open(CACHE);
		
		if (ASSETS.includes(url.pathname)) {
			const aw = await cache.match(event.request);
			if (aw) {
				return aw;
			}
		}

		try {
			const response = await fetch(event.request);
			if (response.status === 200) {
				cache.put(event.request, response.clone());
			}
			return response;
		} catch (error) {
			const cachedResponse = await cache.match(event.request);
			if (cachedResponse) {
				return cachedResponse;
			}
			throw error; // Re-throw to let browser handle naturally
		}
	}

	event.respondWith(respond());
});
