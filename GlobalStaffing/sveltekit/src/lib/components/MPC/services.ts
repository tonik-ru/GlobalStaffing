
import { eStatus, eExchangeTypes, eProxyStateTypes, eAccountType, eWalletType, eAppLockType } from '$lib/services/misc/types';
/* eslint-disable @typescript-eslint/no-unused-vars */
import { writable, get } from 'svelte/store';
import Storage from '$lib/services/utilities/storage';
import { AesEncryptor } from '$lib/services/mpcWallet/services/aesEncryptor';
import { arrayBufferToBase64 } from '$lib/services/utilities/converter';
import { generateAndDownloadTXT } from '$lib/services/utilities/general';
import { accountInformation, storeUpdate } from '$lib/services/utilities/stores';
import { RecurringModals } from '../modals/recurringModals';

const recurringModals = new RecurringModals();
export class MPCGenerate {
	generating: boolean = false;
	SessionUuid: string = '';
}

export class MPCInterface {
	signature = {
		keysAvailable: [] as string[],
		signingInProgress: false,
		signingStartedWaitingTransactionDetails: false
	}

	precofig = async (sync:boolean=false) => {
		const keys = await MPCKeysGetAllStored(sync);
		await storeUpdate(MPCSystemInterface, {'signature.keysAvailable': keys.map((k) => k.key)}, {replace:false});
	}

	requestSignatureDetails = async () => {

	}
}

export class MPCKeysExport {
	open: boolean = false;
	bbkPass: string = '';

	exportKeys = async (selectedKeys:Storage.LocalStorage[]) => {
		const _MPCKeysExportInterface = get(MPCKeysExportInterface);
		const _accountInformation = get(accountInformation);
		const AES = new AesEncryptor();
		const mpcModule = await import('$lib/services/mpcWallet/services');
		const mpcWallet = new mpcModule.MpcWallet();
		let keyString = '';
		for (let key of selectedKeys) {
			let valueDecrypted = "";
			try {
				valueDecrypted = await mpcWallet.decryptKeyLocal(key.value);
				valueDecrypted = await mpcWallet.decompressKey_LZMA(valueDecrypted);
			} catch (error) {
				await recurringModals.error({title:"Error Exporting Keys", text:"Keys can only be exported by their owner."});
				return false;
			}
			// const valueDecrypted = await AES.decryptKey(key.value, _accountInformation.cid); 
			debugger
			keyString += `${key.key}~~!!!!~~${valueDecrypted}~~????~~`;
		}

		const enryptedKeys = await AES.encryptKey(keyString, _MPCKeysExportInterface.bbkPass);
		if (!_MPCKeysExportInterface.bbkPass) {
			throw new Error('Please enter a password to encrypt the keys');
		}
		const k = arrayBufferToBase64(enryptedKeys);
		const file = generateAndDownloadTXT(`WalletKeys-${_accountInformation.uid}-${_accountInformation.cid}-${new Date().getTime()}`, k, true);
	}
}

export class MPCKeysImport {
    open: boolean = false;
	bbkPass: string = '';

	importKeys = async (keys:any[]) => {
		const storage = new Storage();
		const _MPCKeysImportInterface = get(MPCKeysImportInterface);
		const AES = new AesEncryptor();
		const mpcModule = await import('$lib/services/mpcWallet/services');
		const mpcWallet = new mpcModule.MpcWallet();
		for (let key of keys) {
			const decoded = decodeURIComponent(key.blob);
			const k = atob(decoded);
			let decryptedKeys;
			try {
				decryptedKeys = await AES.decryptKey(k, _MPCKeysImportInterface.bbkPass);
			} catch (error) {
				recurringModals.error({title:"Wrong Password", text:"Please enter the correct password to decrypt the keys."});
			}
			const keysArray = decryptedKeys.split('~~????~~');
			await MPCKeysStorageSync();
			for (let key of keysArray) {
				const keyPair = key.split('~~!!!!~~');
				if (!keyPair[0]) {
					continue;
				}
				const keyExists = storage.get(keyPair[0]);
				let keyEncoded = keyPair[1];
				keyEncoded = await mpcWallet.compressKey_LZMA(keyEncoded);
				keyEncoded = await mpcWallet.encryptKeyLocal(keyEncoded);
				if (!keyExists ) {
					
					storage.set(keyPair[0], keyEncoded);
				}
			}
			await recurringModals.hellobar_success({open:true, type:'success', title:'Keys Imported', message:'Keys have been successfully imported.'});
			return true;
		}
	}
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

export const MPCKeysGetAllStored = async (sync:boolean=true) => {
	if (sync) {
		await MPCKeysStorageSync();
	}
	const storage = new Storage();
	const localstorage = storage.getLocalStorageItemsByKeyPrefix("partyKeys-");
	return localstorage;
}

export const MPCWalletCreateInterface = writable(new MPCGenerate);
export const MPCKeysExportInterface= writable(new MPCKeysExport);
export const MPCKeysImportInterface = writable(new MPCKeysImport);
export const MPCSystemInterface = writable(new MPCInterface);