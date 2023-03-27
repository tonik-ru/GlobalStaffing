import type { PageLoad } from './$types';
import { goto } from '$app/navigation';

export const load = (async () => {
	if ('serviceWorker' in navigator) {
		caches.keys().then((cacheNames) => {
			if (cacheNames.length > 1) {
				cacheNames.forEach((cacheName) => {
					caches.delete(cacheName);
				});
			}
		});
	}
	goto('/');
	return {};
}) satisfies PageLoad;
