import { registerSW } from 'virtual:pwa-register';
import Storage from './services/utilities/storage';

let storage = new Storage();

export const bbaRegisterSW = async () => {
	// let currentAppV = storage.getCookie('appV');
	let forceDestorySW = false;
	// if (!currentAppV || currentAppV !== '__AppVersion__') {
	// 	forceDestorySW = true;
	// }
	if ('serviceWorker' in navigator) {
		if (!forceDestorySW) {
			caches.keys().then((cacheNames) => {
				if (cacheNames.length > 2) {
					forceDestorySW = true;
				}
			});
		}
		if (forceDestorySW) {
			console.log('force reset');
			await navigator.serviceWorker.getRegistrations().then(function (registrations) {
				for (let registration of registrations) {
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
		registerSW({
			immediate: false,
		});
	}
	storage.setCookie('appV', '__AppVersion__');
};
