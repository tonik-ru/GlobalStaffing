// import { Dexie, type EntityTable } from 'dexie';
import localForage from 'localforage';

const WINDOW: Window = globalThis.window;
const DOCUMENT: Document = globalThis.document;

export default class Storage {
	platform;

	constructor() {
		this.platform = process.env.DEVICE;
	}

	get(key: string) {
		if (typeof localStorage !== 'undefined') {
			return localStorage.getItem(key);
		} else {
			return '';
		}
	}

	set(key: string, value: string) {
		localStorage.setItem(key, value);
	}

	remove(key: string) {
		localStorage.removeItem(key);
	}

	getLocalStorageItemsByKeyPrefix(prefix): Storage.LocalStorage[] {
		const items: Storage.LocalStorage[] = [];
		for (let i = 0; i < localStorage.length; i++) {
			const key: string = localStorage.key(i) as string;
			if (key && key.startsWith(prefix)) {
				const value = localStorage.getItem(key);
				items.push({ key: key, value: value });
			}
		}
		return items;
	}

	setCookie(name: string, value: string | boolean, expireSECONDS = 60) {
		if (!DOCUMENT) return;
		const date = new Date();
		// Set it expire // default 1 day
		date.setTime(date.getTime() + expireSECONDS * 1000);
		if (this.platform === 'desktop') {
			const secure = WINDOW && WINDOW.location?.protocol === 'https:' ? '; Secure; SameSite=Strict' : '';
			DOCUMENT.cookie = name + '=' + value + '; expires=' + date.toUTCString() + '; path=/' + secure;
		} else {
			localStorage.setItem('__cookie__' + name, JSON.stringify({ value, expire: date.getTime() }));
		}
	}

	getCookie(name: string) {
		if (!DOCUMENT) return;
		if (this.platform === 'desktop') {
			const value = '; ' + DOCUMENT.cookie;
			const parts = value.split('; ' + name + '=');

			if (parts.length == 2) {
				return parts.pop()?.split(';').shift();
			}
			return null;
		} else {
			let value: any = localStorage.getItem('__cookie__' + name);
			try {
				value = JSON.parse(value);
				if (value && value.expire >= Date.now()) {
					return value.value;
				}
			} catch (error) {
				console.log(error);
			}

			localStorage.removeItem('__cookie__' + name);
			return null;
		}
	}

	deleteCookie(name: string) {
		if (!DOCUMENT) return;
		if (this.platform === 'desktop') {
			const date = new Date();
			// Set it expire in -1 days
			date.setTime(date.getTime() + -1 * 24 * 60 * 60 * 1000);
			// Set it
			DOCUMENT.cookie = name + '=; expires=' + date.toUTCString() + '; path=/';
		} else {
			localStorage.removeItem(name);
		}
	}

	getCookiesByNamePrefix(prefix: string) {
		if (!DOCUMENT) return;
		const cookies = DOCUMENT.cookie.split(';');
		const filteredCookies = cookies.filter((cookie) => cookie.trim().startsWith(prefix));
		return filteredCookies.map((cookie) => {
			const parts = cookie.split('=');
			return { name: parts[0].trim(), value: parts[1] ? parts[1].trim() : '' };
		});
	}

	setLocalForage = async (key: string, value: any): Promise<any> => {
		await localForage
			.setItem(key, value)
			.then(function () {
				return localForage.getItem('key');
			})
			.then(function (value) {})
			.catch(function (err) {
				throw new Error(err);
			});
	};

	getLocalForage = async (key: string): Promise<any> => {
		await localForage.getItem(key, function (err, value) {
			console.log('VALUE', value);
			return value;
		});
	};

	removeLocalForage = async (key: string) => {
		await localForage.removeItem(key, function (err) {
			if (err) {
				throw new Error(err);
			}
			return key;
		});
	};

	getLocalForageItemsByKeyPrefix = async (prefexKey: string): Promise<Storage.LocalStorage[]> => {
		const items: Storage.LocalStorage[] = [];
		await localForage.iterate((value, key) => {
			if (key && key.startsWith(prefexKey)) {
				items.push({ key: key, value: value });
			}
		});
		return items;
	};
}

export const setUserStorage = (key: string, value: any) => {
	try {
		const userStorage = localStorage.getItem('userStorage') ?? '{}';
		const userStorageObj = JSON.parse(userStorage);
		userStorageObj[key] = value;
		localStorage.setItem('userStorage', JSON.stringify(userStorageObj));
	} catch (error) {
		throw new Error(error as string);
	}
};

export const getUserStorage = (key: string) => {
	const userStorage = localStorage.getItem('userStorage');
	return userStorage ? JSON.parse(userStorage)[key] : null;
};

export const removeUserStorage = (key: string) => {
	const userStorage = localStorage.getItem('userStorage') ?? '{}';
	const userStorageObj = JSON.parse(userStorage);
	if (userStorageObj[key]) {
		delete userStorageObj[key];
		localStorage.setItem('userStorage', JSON.stringify(userStorageObj));
	}
};
