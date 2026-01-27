import type { PageLoad } from './$types';
import { goto } from '$app/navigation';
import { userLogoff } from '$lib/components/Login/services';

const removeSW = async () => {
	navigator.serviceWorker.getRegistrations().then((registrations) => {
		registrations.forEach((registration) => {
			registration.unregister();
		});
	});

	navigator.serviceWorker.getRegistrations().then(function (registrations) {
		for (const registration of registrations) {
			registration.unregister();
		}
	});

	if (window.navigator && navigator.serviceWorker) {
		navigator.serviceWorker.getRegistrations().then(function (registrations) {
			for (const registration of registrations) {
				registration.unregister();
			}
		});
	}

	if ('caches' in window) {
		caches.keys().then(function (keyList) {
			return Promise.all(
				keyList.map(function (key) {
					return caches.delete(key);
				})
			);
		});
	}

	if ('serviceWorker' in navigator) {
		navigator.serviceWorker.getRegistrations().then(async function (registrations) {
			for (const registration of registrations) {
				// unregister service worker
				console.log('serviceWorker unregistered');
				registration.unregister();

				// await setTimeout(async function () {
				// 	console.log('trying redirect do');
				// 	window.location.replace('/'); // because without redirecting, first time on page load: still service worker will be available
				// }, 3000);
			}
		});
	}
	return true;
};

export const load = (async () => {
	await removeSW();
	await new Promise((resolve) => setTimeout(resolve, 3000));
	console.log('trying redirect do');
	await userLogoff({ auto: true, refresh: true, force: true, allowPublic: false }, 'clear.ts 57');
	window.location.replace('/'); // because without redirecting, first time on page load: still service worker will be available
	return {} satisfies Route.Data;
}) satisfies PageLoad;
