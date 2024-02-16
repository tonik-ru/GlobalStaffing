// import { registerSW } from 'virtual:pwa-register';
import Storage from '$lib/services/utilities/storage';

const storage = new Storage();

export const bbaRegisterSW = async () => {
	const currentAppV = storage.getCookie('appV');
	let forceDestorySW = false;
	if (!currentAppV || currentAppV != `${process.env.__AppVersion__}`) {
		forceDestorySW = true;
	}
	if ('serviceWorker' in navigator) {
		if (!forceDestorySW) {
			const cacheNames = await caches.keys();
			if (cacheNames.length > 1) {
				forceDestorySW = true;
			}
		}
		if (forceDestorySW) {
			console.log('force reset');
			await navigator.serviceWorker.getRegistrations().then(function (registrations) {
				for (const registration of registrations) {
					registration.unregister();
				}
			});
			await caches.keys().then((cacheNames) => {
				cacheNames.forEach((cacheName) => {
					caches.delete(cacheName);
				});
			});
			console.log('destroying SW');
		}
		// registerSW({
		// 	immediate: false
		// });
	}
	storage.setCookie('appV', `${process.env.__AppVersion__}`, 60 * 60 * 24);
};
