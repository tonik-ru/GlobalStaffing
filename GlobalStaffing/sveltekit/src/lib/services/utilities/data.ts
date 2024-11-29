import Storage from './storage';
import fetch from './fetch';

const storage = new Storage();

// type seconds = number;
interface opt {
	storageName?: string; // will replace storage name instead of default name which is taken from actionName
	scope?: string; // will look for specific object key in the response and store only this isolated object
	store?: boolean; // will store into storage (default true)
	loader?: boolean; // will show a full screen loader, if false a top loading line will be shown
	cache?: boolean;
	cacheMaxAgeSeconds?: number;
	forceNewCache?: boolean;
	// cache?: seconds; // cache in seconds
	// cachedStore?: any; // store that will return instead endpoint while cache time is valid
}

declare global {
	interface Window {
		[name: string]: string;
	}
}

export default class Data {
	get(name: string) {
		const wObj = window[name];
		const lsObj = storage.get(name);
		if (wObj) {
			return wObj;
		} else if (lsObj && lsObj != 'undefined') {
			return JSON.parse(lsObj);
		} else {
			return undefined;
		}
	}
	remove(name: string) {
		const wObj = window[name];
		const lsObj = storage.get(name);
		if (wObj) {
			delete window[name];
		}
		if (lsObj && lsObj != 'undefined') {
			storage.remove(name);
		}
	}

	download = async (actionName: string, arg?: any, options?: opt) => {
		try {
			let res: any = undefined;
			let response: any;
			const postConfig = [actionName, arg ? arg : {}];
			if (options && options.cache) {
				postConfig.push({ cache: options.cache ? true : false, cacheMaxAgeSeconds: options.cacheMaxAgeSeconds, forceNewCache: options.forceNewCache ? true : false });
			}
	
			if (options && options.loader) {
				response = await fetch.POSTJSON(...postConfig);
			} else {
				response = await fetch.POSTJSONSILENT(...postConfig);
			}
	
			if (typeof response !== undefined && response?.ok) {
				const r = await response.json();
	
				const store = options && options.store != undefined && options.store == false ? false : true;
				if (store && options && options.storageName) {
					window[options.storageName] = options.scope ? r[options.scope] : r;
					storage.set(options.storageName, JSON.stringify(options.scope ? r[options.scope] : r));
				} else if (store) {
					window[actionName] = options && options.scope ? r[options.scope] : r;
					storage.set(actionName, JSON.stringify(options && options.scope ? r[options.scope] : r));
				}
				if (options && options.scope) {
					res = r[options.scope];
				} else {
					res = r;
				}
			}
			return res;
		} catch (error) {
			throw error;
		}
	};
}
