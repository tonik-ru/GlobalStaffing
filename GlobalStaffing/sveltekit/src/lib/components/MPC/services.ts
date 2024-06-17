
import { eStatus, eExchangeTypes, eProxyStateTypes, eAccountType, eWalletType, eAppLockType } from '$lib/services/misc/types';
/* eslint-disable @typescript-eslint/no-unused-vars */
import { writable, get } from 'svelte/store';
import Storage from '$lib/services/utilities/storage';

export class MPCGenerate {
	generating: boolean = false;
	SessionUuid: string = '';
}

export class MPCKeysExport {
	open: boolean = false;

}

export class MPCKeysImport {
    open: boolean = false;
}

export const MPCKeysStorageSync = async () => {
	const storage = new Storage();
	const localstorage = storage.getLocalStorageItemsByKeyPrefix("partyKeys-");
	const indexdb = await storage.getLocalForageItemsByKeyPrefix("partyKeys-");
	if (localstorage.length === indexdb.length) {
		return true;
	}

	for (let idb of indexdb) {
		if (localstorage.find((ls) => ls.key === idb.key)) {
			continue;
		} else {
			storage.set(idb.key, idb.value);
		}
	}

	for (let ls of localstorage) {
		if (indexdb.find((idb) => idb.key === ls.key)) {
			continue;
		} else {
			await storage.setLocalForage(ls.key, ls.value);
		}
	}

	return true;
}

export const MPCKeysGetAllStored = async () => {
	await MPCKeysStorageSync();
	const storage = new Storage();
	const localstorage = storage.getLocalStorageItemsByKeyPrefix("partyKeys-");
	return localstorage;
}

export const MPCWalletCreateInterface = writable(new MPCGenerate);
export const MPCKeysExportInterface= writable(new MPCKeysExport);
export const MPCKeysImportInterface = writable(new MPCKeysImport);