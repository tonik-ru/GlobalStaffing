
import { eStatus, eExchangeTypes, eProxyStateTypes, eAccountType, eWalletType, eAppLockType } from '$lib/services/misc/types';
/* eslint-disable @typescript-eslint/no-unused-vars */
import { writable, get } from 'svelte/store';
import Storage from '$lib/services/utilities/storage';
import { AesEncryptor } from '$lib/services/mpcWallet/services/aesEncryptor';
import { arrayBufferToBase64, base64StringToArrayBuffer } from '$lib/services/utilities/converter';
import { generateAndDownloadTXT } from '$lib/services/utilities/general';
import { accountInformation, accounts, storeUpdate } from '$lib/services/utilities/stores';
import { RecurringModals } from '../modals/recurringModals';
import { Approvals } from '$lib/components/Header/services';
import { Payments, PaymentsInterface } from '$lib/components/Payments/services';
import fetch from '$lib/services/utilities/fetch';
import * as bigintConversion from 'bigint-conversion';

const recurringModals = new RecurringModals();

export class MPCGenerateSteps { // used for both generating and signing
	activeStepText = "";
	prepareStepsTotal = 0;
	prepareStepsActive = 0;
	mpcSpecificSteps = 0;
	mpcSpecificActiveStep = 0;
	mpcSpecificActiveStepText = "";
}
export class MPCGenerate {
	generating: boolean = false;
	SessionUuid: string = '';
}

export class MPCInterface {
	signature = {
		transactionID: 0,
		keysAvailable: [] as string[],
		signingInProgress: false,
		signingStartedWaitingTransactionDetails: false,
		importKeyNeeded:false,
		importSeekKey : '',
		signingItem: {} as ServerAPI.Transactions.processTransactionSignatureResponse,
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
		const _accounts = get(accounts);
		const _accountInformation = get(accountInformation);
		const AES = new AesEncryptor();
		const mpcModule = await import('$lib/services/mpcWallet/services');
		const mpcWallet = new mpcModule.MpcWallet();
		let keyString = '';
		for (let key of selectedKeys) {
			// let valueDecrypted = "";
			// try {
			// 	valueDecrypted = await mpcWallet.decryptKeyLocal(key.value);
			// 	valueDecrypted = await mpcWallet.decompressKey_LZMA(valueDecrypted);
			// } catch (error) {
			// 	await recurringModals.error({title:"Error Exporting Keys", text:"Keys can only be exported by their owner."});
			// 	return false;
			// }
			// const valueDecrypted = await AES.decryptKey(key.value, _accountInformation.cid); 
			keyString += `${key.key}~~!ii!~~${_accountInformation.cid}~~!!!!~~${key.value}~~????~~`;
		}

		// const enryptedKeys = await AES.encryptKey(keyString, _MPCKeysExportInterface.bbkPass);
		// if (!_MPCKeysExportInterface.bbkPass) {
		// 	throw new Error('Please enter a password to encrypt the keys');
		// }
		// const k = arrayBufferToBase64(enryptedKeys);
		let fileName = `BBKBulk-${new Date().getTime()}`
		if (selectedKeys.length === 1) {
			const accID = _accounts.find((a) => a.coldStorageID === selectedKeys[0].key.split(/partyKeys-\d+-/)[1]);
			fileName = `BBK-${accID?.id}`;
		}
			
		const file = generateAndDownloadTXT(fileName, keyString, true);
	}
}

export class MPCKeysImport {
    open: boolean = false;
	bbkPass: string = '';

	

	importKeys = async (keys:any[], announceResult=true, seekKey:string = "", importedByFile=true) => {
		const storage = new Storage();
		const approvals = new Approvals();
		const _MPCKeysImportInterface = get(MPCKeysImportInterface);
		const _accountInformation = get(accountInformation);
		const AES = new AesEncryptor();
		const mpcModule = await import('$lib/services/mpcWallet/services');
		const mpcWallet = new mpcModule.MpcWallet();
		let r = false;
		for (let key of keys) {
			let k:string = "";
			if (importedByFile) {
				const decoded = decodeURIComponent(key.blob);
				k = atob(decoded);
			} else {
				k = key;
			}
			// let decryptedKeys;
			// try {
			// 	decryptedKeys = await AES.decryptKey(k, _MPCKeysImportInterface.bbkPass);
			// } catch (error) {
			// 	recurringModals.error({title:"Wrong Password", text:"Please enter the correct password to decrypt the keys."});
			// }
			
			const keysArray = k.split('~~????~~');
			await MPCKeysStorageSync();
			let imported = 0;
			let incorrectCustomer = 0;
			let keysAlreadyExist = 0;
			let givenKeyPairNames: string[] = [];
			for (let key of keysArray) {
				const keyPair = key.split('~~!!!!~~');
				if (!keyPair[0]) {
					continue;
				}
				const keyPairName = keyPair[0].split("~~!ii!~~")[0];
				const keyCMatch = Number(keyPair[0].split("~~!ii!~~")[1]) ?? -1;
				if (_accountInformation.cid !== keyCMatch) {
					incorrectCustomer += 1;
					continue;
				}
				givenKeyPairNames.push(keyPairName.replace(/partyKeys-\d+-/, ""));
				const keyExists = storage.get(keyPairName);
				// let keyEncoded = keyPair[1];
				// keyEncoded = await mpcWallet.compressKey_LZMA(keyEncoded);
				// keyEncoded = await mpcWallet.encryptKeyLocal(keyEncoded);
				if (!keyExists ) {
					storage.set(keyPairName, keyPair[1]);
					await storage.setLocalForage(keyPairName, keyPair[1]);
				} else {
					keysAlreadyExist += 1;
				}
				imported += 1;
			}
			if (imported) {
				r = true;
				if (announceResult) {
					await recurringModals.hellobar_success({open:true, type:'success', title:'Keys Imported', message:'Keys have been successfully imported.'});
				}
			} else {
				if (announceResult) {
					await recurringModals.hellobar_success({open:true, type:"warning", title:'No Keys Imported', message:`${keysAlreadyExist ? "Keys already exists in your account." : incorrectCustomer > 0 ? "Imported keys do not match your account.": "" }`});
				}
			}
			if (seekKey) {
				if (givenKeyPairNames.includes(seekKey)) {
					r = true;
					await recurringModals.hellobar_success({open:true, type:'success', title:'Keys Imported', message:'The keys have been successfully imported.'});
				} else {
					r = false;
					await recurringModals.hellobar_success({open:true, type:'warning', title:'No Keys Imported', message:`Required key not found in the imported keys.`});
				}
				
			}

		}

		const _MPCInterface = get(MPCSystemInterface);
		await _MPCInterface.precofig(true);
		await approvals.getApprovals();
		return r;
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

export const MPCKeysDelete = async (keyName:string) => {
	if (!keyName.startsWith("partyKeys-")) {
		keyName = `partyKeys-3-${keyName}`;
	}
	const storage = new Storage();
	storage.remove(keyName);
	await storage.removeLocalForage(keyName);
	await MPCKeysStorageSync();
}

export const MPCWalletRecoverInit = async (account:iAccountView3) => {
	const _MPCRecoverInterface = get(MPCRecoverInterface);
	_MPCRecoverInterface.open = true;
	_MPCRecoverInterface.account = account;
	await storeUpdate(MPCRecoverInterface, _MPCRecoverInterface, {replace:true});
}

export class MPCRecovery {
	open: boolean = false;
	account: iAccountView3 = {} as iAccountView3;
	recoveryWalletAddress: string = '';

	startRecovery = async (auth=false) => {
		const payments = new Payments();
		await payments.resetWizard();
		const _MPCRecoverInterface = get(MPCRecoverInterface);
		const _PaymentsInterface = get(PaymentsInterface);
		_PaymentsInterface.ui.allowCreateTransaction = true;
		_PaymentsInterface.transactionInput.startRecovery = true;
		_PaymentsInterface.transactionInput.prefill = 100;
		_PaymentsInterface.transactionInput.fromAccountID = _MPCRecoverInterface.account.id;
		_PaymentsInterface.transactionInput.toAddress = _MPCRecoverInterface.recoveryWalletAddress;
		await storeUpdate(PaymentsInterface, _PaymentsInterface, {replace:true});
		// _PaymentsInterface.transactionInput.fromCoin.coinCode = this.account.coins[0].coinCode;
		// _PaymentsInterface.transactionInput.fromCoin.network = this.account.coins[0].network;
		// _PaymentsInterface.transactionInput.toCoin.coinCode = this.account.coins[0].coinCode;
		// _PaymentsInterface.transactionInput.toCoin.network = this.account.coins[0].network;

		await payments.createTransaction(auth);
	}

	
}

export class MPCRecoveryAdmin {
	open: boolean = false;
	transactionID: number = 0;
	recovery: ServerAPI.MPC.mpcRecoveryDetails = {} as ServerAPI.MPC.mpcRecoveryDetails;

	startMPCRecoveryAdmin = async (transactionID:number, recovery:ServerAPI.MPC.mpcRecoveryDetails) => {
		const _MPCRecoverAdminInterface = get(MPCRecoverAdminInterface);
		_MPCRecoverAdminInterface.open = true;
		_MPCRecoverAdminInterface.transactionID = transactionID;
		_MPCRecoverAdminInterface.recovery = recovery;
		await storeUpdate(MPCRecoverAdminInterface, _MPCRecoverAdminInterface, {replace:true});
	}

	initiateAdminRecoveryProcess = async (key:string) => {
		try {
			const module = await import('$lib/services/mpcWallet/services/dataEncryptorService');
			const AES = new AesEncryptor();
			const dataEncryptorService = new module.DataEncryptorService();
			const _MPCRecoverAdminInterface = get(MPCRecoverAdminInterface);
			
			if (_MPCRecoverAdminInterface.recovery.admin1CompleteDate?.startsWith("000")) {
				const data = _MPCRecoverAdminInterface.recovery.data;
				const dataKey = data.split("\r\n")[0];
				const dataPair = data.split("\r\n")[1];
				// TODO: remove hardcode
				_MPCRecoverAdminInterface.recovery.admin1Key = "MIIEvAIBADANBgkqhkiG9w0BAQEFAASCBKYwggSiAgEAAoIBAQDRcTmQUmaZKehNfwn8Nc1oRdKwsz54u/2DzXsQO2NY5p0ymDldJug94CER1zmLNiS9DNUvJ/ZPB2krjZsaa+LJ4WxrGVBk7Swfb+I2RKky4I/gTff/gSdEe2L8SvUOC4JNZrS4JLTJD3rCStCrf2NV8C8V9KxViqSw3QWK3HLxIxy9x1bL1aZgNQNYDYHSeTunLbgli/7sZG4jkaztmvV9iqcd3WPq+aHlEMNqqWEqIczNRdKrmcPuNkoPmpVq0T5RJ20GV4bJ1iaAkhi+uyoyvgAIvMVREO0S9TEuT6Ra7Sn/O3DVImuKTyfZvHbEuhZPxpX2mLJ/1a0vBTOmdSOvAgMBAAECggEACd+WEJ0p1AebOWgHPvoEVGmSPJ0+kS9/jIKXzhSWot7AQ13UunT2ltAljvM/9bWYNsdPl3kBTglx5kk3KiAy4UR8uXHIjfF2VocOOXO0LD9U2QSj78oVYU+Vw4H/GmnleyOf2lx0n1PY/CbNvn/zXV5Ewfq2UxQFnobU14575q0krv4MlHlGHxppPfVzawJPnXZG3mmcCFhEfMVVJSmUqXkqgNJ4Ypb4jZnH0uUxDIcyxefwoxyWedsTU1f3nnn4dEgLkKvFifKZDnLghTBHD0w7ZFoibvUFuNM1p4VyzouWkAdp6gmdeSsDrYAsewexdjfa6ZifoZoIfHS3wHxsOQKBgQD4tEbp0FPsEgBFTIcnL9ZaTsQ4hTAr3d5zVTlbxqGpEvZlblvnTEW2W57tL57QKn+4aEZ3mr2k5CKjd++owW4jzl41tPIvkRYjIe3DClollh8md5hoCOe9Jb3UsSVTiEsKfkPVBy1o/vi9Af8ifXFqn+wadz824VlG3j/AAbSp+QKBgQDXlhkXd7pbBnIH99RLmWtvjd3ZjoD+BivB9cKtK43M7gLreCgajHGegumT4rW4lotkY3JnsqtZoIHXXO+pN5xzBv3DS1GvaMxb8c8inXwNOR8P4CXqQ0aWkCCTfV0qVZAXf3pJHOvk8HiHDkZM7aer+/oKr5Jjxx2j9xk1EP7k5wKBgDdTS08qM/EZFAxWeN5jyuhuC0KThmLLyXeYptjeuAm3mS55PWKX2g42FYWoCUk/mwf30m069CMhSP9aZ+r/lLPMbbK+3P1t5iHMo2q2+9TOr4FMK5BBIuQ16CPPgIEzmZXs/sP+A8EOr2DEd/BBPaC9kLVWf66CtOyJ9l6NQpZpAoGAOlfcooU8YbX01kMzqOH0OVRjXaU7M4PoA63G6aaH0ZX4JFF4SPcJKKS1IdiQ5UuYnapsI7Quuyq8+NOl6F2scVTLCDcx/A6Yf6mJLQ0BrXJv/ZPjrupWCBkpN8ENnY9aV4GgTnkNPf/2Hla2n8sRPXIL0SiCrY4Nb3pH0ByxXrECgYAITN7sgc7+TCZsiRsKib6SltwHxSpErzE/MnA3ldl1lArMsalPsUCObjRKIyq4bwqLT3dgHzG7A1VQetlqjP98pPpbKGagdCgfD9MSu52a5mAHqaYl94svlwbzMOftkZHJoYywfs1xm1+TRzetQ0fePQYCvWale1plJx6a8cQ62w==";
				const aesKey = await dataEncryptorService.decrypt(dataKey, _MPCRecoverAdminInterface.recovery.admin1Key);
				const decrypted = await AES.decrypt(aesKey, new Uint8Array(base64StringToArrayBuffer(dataPair)));
				const decryptedtext = bigintConversion.bufToText(decrypted.plaintext);
	
				_MPCRecoverAdminInterface.recovery.admin1CompleteDate = new Date().toISOString();
				_MPCRecoverAdminInterface.recovery.data = decryptedtext;
	
				const request = await this.processTransactionRecovery(_MPCRecoverAdminInterface.transactionID, _MPCRecoverAdminInterface.recovery);
				return request;
			} else {
				// TODO: remove hardcode
				_MPCRecoverAdminInterface.recovery.admin2Key = "MIIEvAIBADANBgkqhkiG9w0BAQEFAASCBKYwggSiAgEAAoIBAQDRcTmQUmaZKehNfwn8Nc1oRdKwsz54u/2DzXsQO2NY5p0ymDldJug94CER1zmLNiS9DNUvJ/ZPB2krjZsaa+LJ4WxrGVBk7Swfb+I2RKky4I/gTff/gSdEe2L8SvUOC4JNZrS4JLTJD3rCStCrf2NV8C8V9KxViqSw3QWK3HLxIxy9x1bL1aZgNQNYDYHSeTunLbgli/7sZG4jkaztmvV9iqcd3WPq+aHlEMNqqWEqIczNRdKrmcPuNkoPmpVq0T5RJ20GV4bJ1iaAkhi+uyoyvgAIvMVREO0S9TEuT6Ra7Sn/O3DVImuKTyfZvHbEuhZPxpX2mLJ/1a0vBTOmdSOvAgMBAAECggEACd+WEJ0p1AebOWgHPvoEVGmSPJ0+kS9/jIKXzhSWot7AQ13UunT2ltAljvM/9bWYNsdPl3kBTglx5kk3KiAy4UR8uXHIjfF2VocOOXO0LD9U2QSj78oVYU+Vw4H/GmnleyOf2lx0n1PY/CbNvn/zXV5Ewfq2UxQFnobU14575q0krv4MlHlGHxppPfVzawJPnXZG3mmcCFhEfMVVJSmUqXkqgNJ4Ypb4jZnH0uUxDIcyxefwoxyWedsTU1f3nnn4dEgLkKvFifKZDnLghTBHD0w7ZFoibvUFuNM1p4VyzouWkAdp6gmdeSsDrYAsewexdjfa6ZifoZoIfHS3wHxsOQKBgQD4tEbp0FPsEgBFTIcnL9ZaTsQ4hTAr3d5zVTlbxqGpEvZlblvnTEW2W57tL57QKn+4aEZ3mr2k5CKjd++owW4jzl41tPIvkRYjIe3DClollh8md5hoCOe9Jb3UsSVTiEsKfkPVBy1o/vi9Af8ifXFqn+wadz824VlG3j/AAbSp+QKBgQDXlhkXd7pbBnIH99RLmWtvjd3ZjoD+BivB9cKtK43M7gLreCgajHGegumT4rW4lotkY3JnsqtZoIHXXO+pN5xzBv3DS1GvaMxb8c8inXwNOR8P4CXqQ0aWkCCTfV0qVZAXf3pJHOvk8HiHDkZM7aer+/oKr5Jjxx2j9xk1EP7k5wKBgDdTS08qM/EZFAxWeN5jyuhuC0KThmLLyXeYptjeuAm3mS55PWKX2g42FYWoCUk/mwf30m069CMhSP9aZ+r/lLPMbbK+3P1t5iHMo2q2+9TOr4FMK5BBIuQ16CPPgIEzmZXs/sP+A8EOr2DEd/BBPaC9kLVWf66CtOyJ9l6NQpZpAoGAOlfcooU8YbX01kMzqOH0OVRjXaU7M4PoA63G6aaH0ZX4JFF4SPcJKKS1IdiQ5UuYnapsI7Quuyq8+NOl6F2scVTLCDcx/A6Yf6mJLQ0BrXJv/ZPjrupWCBkpN8ENnY9aV4GgTnkNPf/2Hla2n8sRPXIL0SiCrY4Nb3pH0ByxXrECgYAITN7sgc7+TCZsiRsKib6SltwHxSpErzE/MnA3ldl1lArMsalPsUCObjRKIyq4bwqLT3dgHzG7A1VQetlqjP98pPpbKGagdCgfD9MSu52a5mAHqaYl94svlwbzMOftkZHJoYywfs1xm1+TRzetQ0fePQYCvWale1plJx6a8cQ62w==";
				const data = _MPCRecoverAdminInterface.recovery.data;
				const dataKey = data.split("\r\n")[0];
				const dataPair = data.split("\r\n")[1];
				const aesKey = await dataEncryptorService.decrypt(dataKey, _MPCRecoverAdminInterface.recovery.admin2Key);
				const decrypted = await AES.decrypt(aesKey, new Uint8Array(base64StringToArrayBuffer(dataPair)));
				const sceletonKeyPair:string = bigintConversion.bufToText(decrypted.plaintext);
				console.log('%csrc\lib\components\MPC\services.ts:305 sceletonKeyPair', 'color: #007acc;', sceletonKeyPair);
	
				_MPCRecoverAdminInterface.recovery.admin2CompleteDate = new Date().toISOString();
				const request = await this.processTransactionRecovery(_MPCRecoverAdminInterface.transactionID, _MPCRecoverAdminInterface.recovery);
	
				return {key:sceletonKeyPair, transactionID:_MPCRecoverAdminInterface.transactionID};
			}	
		} catch (error) {
			return false
		}
	}

	processTransactionRecovery = async (transactionID:number, details:ServerAPI.MPC.mpcRecoveryDetails) => {
		const request = await fetch.POSTJSON('processTransactionRecovery', {transactionID, details});
		let res = false;
		if (request.ok) {
			res = true;
		}
		return res;
	}
}

export const MPCWalletCreateInterface = writable(new MPCGenerate);
export const MPCKeysExportInterface= writable(new MPCKeysExport);
export const MPCKeysImportInterface = writable(new MPCKeysImport);
export const MPCSystemInterface = writable(new MPCInterface);
export const MPCOperationalStepsInterface = writable(new MPCGenerateSteps);
export const MPCRecoverInterface = writable(new MPCRecovery);
export const MPCRecoverAdminInterface = writable(new MPCRecoveryAdmin);