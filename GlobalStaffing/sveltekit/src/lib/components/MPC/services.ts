import { eStatus, eExchangeTypes, eProxyStateTypes, eAccountType, eWalletType, eAppLockType } from '$lib/services/misc/types';
/* eslint-disable @typescript-eslint/no-unused-vars */
import { writable, get } from 'svelte/store';
import Storage from '$lib/services/utilities/storage';
import { AesEncryptor } from '$lib/services/mpcWallet/services/aesEncryptor';
import { arrayBufferToBase64, base64StringToArrayBuffer } from '$lib/services/utilities/converter';
import { generateAndDownloadTXT, sleep } from '$lib/services/utilities/general';
import { accountInformation, accounts, storeUpdate } from '$lib/services/utilities/stores';
import { RecurringModals } from '../modals/recurringModals';
import { Approvals } from '$lib/components/Header/services';
import { Payments, PaymentsStore } from '$lib/components/Payments3/services';
import fetch from '$lib/services/utilities/fetch';
import * as bigintConversion from 'bigint-conversion';
import { Accounts, getApp, paddedBigintToHex, saveApp } from '../Accounts/services';
import { DashboardGroups, getAccounts } from '../Dashboard/services';
import { pendingApprovalsInterface } from '$components/Approvals/services';
import { updatePermissions } from '$lib/services/utilities/permissions';

const recurringModals = new RecurringModals();

export class MPCGenerateSteps {
	// used for both generating and signing
	activeStepText = '';
	prepareStepsTotal = 0;
	prepareStepsActive = 0;
	mpcSpecificSteps = 0;
	mpcSpecificActiveStep = 0;
	mpcSpecificActiveStepText = '';

	mpcLoaderTitle = 'Signing Transaction';

	mpcBulkSigningSteps = 0;
	mpcBulkSigningActiveStep = 0;
	mpcBulkSigningActiveStepText = '';
}
type mpcSignStep = {
	title: string;
	step: number;
	description?: string;
	completed: boolean;
	active: boolean;
};
type mpcSignSteps = {
	id: string;
	details: ServerAPI.MPC.TransactionSigningDetailsResponseDto | undefined;
	steps: mpcSignStep[];
};
export class MPCGenerateAdvancedSteps {
	title = 'Signing in Progress';
	description = '';
	txID = 0;
	txLastError = '';
	txLastErrorSeverity = 0;
	signatures: mpcSignSteps[] = [];
	multipleSignatures = false;
	eventKey = 0;
}

export const MPCSignProgressUI = (config: { txID: number; title?: string; txLastError?: string; txLastErrorSeverity?: number }) => {
	const store = get(MPCOperationalAdvancedStepsInterface);
	store.txID = config.txID;
	if (config.title) {
		store.title = config.title;
	}
	if (config.txLastError) {
		store.txLastError = config.txLastError;
	}
	if (config.txLastErrorSeverity) {
		store.txLastErrorSeverity = config.txLastErrorSeverity;
	}
	store.eventKey++;
	storeUpdate(MPCOperationalAdvancedStepsInterface, store, { replace: true });
};
export const MPCSignProgressUIReset = async () => {
	await storeUpdate(MPCOperationalAdvancedStepsInterface, new MPCGenerateAdvancedSteps(), { replace: true });
};
export const MPCSignProgressUIInsertSteps = (
	id: string | undefined,
	details: ServerAPI.MPC.TransactionSigningDetailsResponseDto | undefined,
	multipleSignatures: boolean = false,
	txID: number = 0
) => {
	const store = get(MPCOperationalAdvancedStepsInterface);
	if (id !== undefined && store.signatures.findIndex((s) => s.id === id) > -1) {
		store.signatures.splice(
			store.signatures.findIndex((s) => s.id === id),
			1
		);
	} else if (id === undefined && store.signatures.length) {
		return;
	} else if (store.signatures.length === 1 && id === store.signatures[0].id) {
		return;
	} else if (store.signatures.length && store.signatures.some((s) => !s.id)) {
		store.signatures.splice(
			store.signatures.findIndex((s) => !s.id),
			1
		);
	}

	const steps: mpcSignStep[] = [];
	const messageCount = details?.MessagesToSign?.length || 1;

	for (let msgIdx = 0; msgIdx < messageCount; msgIdx++) {
		const msgPrefix = messageCount > 1 ? `Broadcast ${msgIdx + 1}/${messageCount} - ` : '';
		for (let i = 0; i < 6; i++) {
			let title = 'Initiating secure signature broadcast';
			if (i > 0) {
				title = i === 5 ? 'Finalizing signature' : `Signing round ${i}`;
			}
			steps.push({
				title: `${msgPrefix}${title}`,
				step: msgIdx * 6 + i + 1,
				description: '',
				completed: false,
				active: false
			});
		}
	}
	store.signatures = [{ id: id ?? '', details, steps: steps }];
	if (store.multipleSignatures && !multipleSignatures && (store.txID === details?.TransactionId || store.txID === txID)) {
		multipleSignatures = true;
	}
	store.multipleSignatures = multipleSignatures;
	store.eventKey++;
	storeUpdate(MPCOperationalAdvancedStepsInterface, store, { replace: true });
};
export const MPCSignProgressUIActivateStep = (step: 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10, messageIndex: number = 0) => {
	const store = get(MPCOperationalAdvancedStepsInterface);
	const incompleteSignatures = store.signatures.find((s) => !s.steps.every((step) => step.completed));
	if (incompleteSignatures) {
		const adjustedStep = messageIndex * 6 + step;
		for (let i = 0; i < incompleteSignatures.steps.length; i++) {
			if (!incompleteSignatures.steps[i]) {
				break;
			}
			if (i < adjustedStep - 1) {
				incompleteSignatures.steps[i].active = false;
				incompleteSignatures.steps[i].completed = true;
			} else if (i === adjustedStep - 1) {
				incompleteSignatures.steps[i].active = true;
				incompleteSignatures.steps[i].completed = false;
			} else {
				incompleteSignatures.steps[i].active = false;
				incompleteSignatures.steps[i].completed = false;
			}
		}
	}
	store.eventKey++;
	storeUpdate(MPCOperationalAdvancedStepsInterface, store, { replace: true });
};

export class MPCGenerate {
	generating: boolean = false;
	SessionUuid: string = '';
}

export class MPCInterface {
	signature = {
		transactionID: 0,
		keysAvailable: [] as string[],
		signingInProgress: false,
		signingSuccess: false,
		signingRequestedByUser: false,
		signingStartedWaitingTransactionDetails: false,
		importKeyNeeded: false,
		importSeekKey: '',
		signingItem: {} as ServerAPI.Transactions.processTransactionSignatureResponse,
		multipleTransactionsApproved: false, // used for staking - will show a modal to approve multiple transactions first
		txDetails: undefined as ServerAPI.MPC.TransactionSigningDetailsResponseDto | undefined,
		expectedTransactionsCountAtStart: 0,
		approvalObject: undefined as ServerAPI.Transactions.processTransactionSignatureResponse | undefined
	};

	precofig = async (sync: boolean = false) => {
		const keys = await MPCKeysGetAllStored(sync);
		await storeUpdate(MPCSystemInterface, { 'signature.keysAvailable': keys.map((k) => k.key) }, { replace: false });
	};

	requestSignatureDetails = async () => {};
}

export class MPCBulkClass {
	signature = {
		open: false,
		transactionID: 0,
		signingItems: [] as ServerAPI.Transactions.processTransactionSignatureResponse[],
		signingItem: undefined as ServerAPI.Transactions.processTransactionSignatureResponse | undefined,
		requiresDifferentMPCKeys: false,
		requestsByWalletID: {} as Record<string, ServerAPI.Transactions.processTransactionSignatureResponse[]>,
		bulkKeys: [] as { name: string; key: string; cid?: string }[],
		importSeekKey: ''
	};

	updateAvailableKeys = async (item: ServerAPI.Transactions.processTransactionSignatureResponse, imported: { imported: boolean; keyPair: { name: string; key: string; cid?: string } }) => {
		const _MPCBulkInterface = get(MPCBulkInterface);
		let array = _MPCBulkInterface.signature.requestsByWalletID[item.coldStorageID];
		let newArray: any[] = [];
		for (let i of array) {
			newArray.push({ ...i, _coldKeyAvailable: imported.keyPair?.key && imported.keyPair?.name?.includes(i.coldStorageID) ? true : false });
		}
		_MPCBulkInterface.signature.bulkKeys.push(imported.keyPair);
		_MPCBulkInterface.signature.requestsByWalletID[item.coldStorageID] = newArray;
		await storeUpdate(MPCBulkInterface, _MPCBulkInterface, { replace: true });
	};
}

export class MPCKeysExport {
	open: boolean = false;
	bbkPass: string = '';

	exportKeys = async (selectedKeys: Storage.LocalStorage[]) => {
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
		let fileName = `BBKBulk-${new Date().getTime()}`;
		if (selectedKeys.length === 1) {
			const accID = _accounts.find((a) => a.coldStorageID === selectedKeys[0].key.split(/partyKeys-\d+-/)[1]);
			fileName = `${accID?.id}-${accID?.name}`;
		}

		const file = generateAndDownloadTXT(fileName, keyString, true);
	};
}

export class MPCKeysImport {
	open: boolean = false;
	bbkPass: string = '';

	//keys: any[], seekKey: string = '', importedByFile = true, storeKey = false
	processKey = async (config: { keys: any[]; seekKey?: string; importedByFile?: boolean; storeKey?: boolean; customerID?: number }) => {
		const { keys, seekKey = '', importedByFile = true, storeKey = false, customerID = undefined } = config;
		const storage = new Storage();
		const _accountInformation = get(accountInformation);
		const useCID = customerID || _accountInformation.cid;
		// const AES = new AesEncryptor();
		const mpcModule = await import('$lib/services/mpcWallet/services');
		const mpcWallet = new mpcModule.MpcWallet();
		let keyPairName = '';
		let keyPair = [''];
		let r = false;
		let keysAlreadyExist = 0;
		let incorrectCustomer = 0;
		let givenKeyPairNames: string[] = [];
		for (let key of keys) {
			let k: string = '';
			if (importedByFile) {
				const decoded = decodeURIComponent(key.blob);
				k = atob(decoded);
			} else {
				k = key;
			}

			const keysArray = k.split('~~????~~');
			await MPCKeysStorageSync();
			let imported = 0;
			for (let keyParsed of keysArray) {
				if (keyParsed === '') {
					continue;
				}
				if (keyParsed) {
					keyPair = keyParsed.split('~~!!!!~~');
				}
				if (!keyPair[0]) {
					continue;
				}
				keyPairName = keyPair[0].split('~~!ii!~~')[0];
				const keyCMatch = Number(keyPair[0].split('~~!ii!~~')[1]) ?? -1;
				if (useCID !== keyCMatch) {
					incorrectCustomer += 1;
					continue;
				}
				const shortName = keyPairName.replace(/partyKeys-\d+-/, '');
				givenKeyPairNames.push(shortName);

				const keyExists = storage.get(keyPairName);
				if (!keyExists) {
					const seekKeyShort = seekKey.replace(/^partyKeys-\d+-/, '') || seekKey;
					const isMatchingKey = shortName === seekKeyShort || givenKeyPairNames.includes(seekKey);
					if (storeKey && seekKey && isMatchingKey) {
						storage.set(keyPairName, keyPair[1]);
						await storage.setLocalForage(keyPairName, keyPair[1]);
						imported += 1;
					}
				} else {
					keysAlreadyExist += 1;
				}
			}
			if (imported) {
				r = true;
			}
		}

		return {
			imported: r,
			keysAlreadyExist: keysAlreadyExist > 0,
			keyMatch: givenKeyPairNames.includes(seekKey),
			incorrectCustomer: incorrectCustomer > 0,
			givenKeyPairNames: givenKeyPairNames,
			keyPair: { name: keyPairName, key: keyPair[1] }
		};
	};
	//keys: any[], announceResult = true, seekKey: string = '', importedByFile = true, storeKey = false
	importKeys = async (config: { keys: any[]; announceResult?: boolean; seekKey?: string; importedByFile?: boolean; storeKey?: boolean; customerID?: number }) => {
		const { keys, announceResult = true, seekKey = '', importedByFile = true, storeKey = false, customerID = undefined } = config;
		const r = await this.processKey({ keys: keys, seekKey: seekKey, importedByFile: importedByFile, storeKey: storeKey, customerID: customerID });
		if (r.imported) {
			if (announceResult) {
				await recurringModals.hellobar_success({ open: true, type: 'success', title: 'Keys Imported', message: 'Keys have been successfully imported.' });
			}
		} else {
			if (announceResult) {
				await recurringModals.hellobar_success({
					open: true,
					type: 'warning',
					title: 'No Keys Imported',
					message: `${r.keysAlreadyExist ? 'Keys already exists in your account.' : r.incorrectCustomer ? 'Imported keys do not match your account.' : ''}`
				});
			}
		}
		if (seekKey) {
			if (r.givenKeyPairNames.includes(seekKey)) {
				r.imported = true;
				await recurringModals.hellobar_success({ open: true, type: 'success', title: 'Key Matched', message: 'Proceeding with transaction.' });
			} else {
				r.imported = false;
				await recurringModals.hellobar_success({ open: true, type: 'warning', title: 'Key Mismatch', message: `Required key not provided.` });
			}
		}

		const approvals = new Approvals();
		const _MPCInterface = get(MPCSystemInterface);
		await _MPCInterface.precofig(true);
		await approvals.getApprovals();
		return { imported: r.imported, keyPair: r.keyPair };
	};
}
export class MPCKeysImportMethod {
	droppedFileEvent: any = undefined;
	mpcKeyByClip: string = '';
	trustDevice: boolean = false;
}
export const MPCKeysImportMethodInterface = writable(new MPCKeysImportMethod());

export const MPCKeysStorageSync = async () => {
	const storage = new Storage();
	const localstorage = storage.getLocalStorageItemsByKeyPrefix('partyKeys-');
	const indexdb = await storage.getLocalForageItemsByKeyPrefix('partyKeys-');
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
};

export const MPCKeysGetAllStored = async (sync: boolean = true) => {
	if (sync) {
		await MPCKeysStorageSync();
	}
	const storage = new Storage();
	const localstorage = storage.getLocalStorageItemsByKeyPrefix('partyKeys-');
	return localstorage;
};

export const MPCKeysDelete = async (keyName: string) => {
	if (!keyName.startsWith('partyKeys-')) {
		keyName = `partyKeys-3-${keyName}`;
	}
	const storage = new Storage();
	storage.remove(keyName);
	await storage.removeLocalForage(keyName);
	await MPCKeysStorageSync();
};

export const MPCWalletRecoverInit = async (account: iAccountView3) => {
	const _MPCRecoverInterface = get(MPCRecoverInterface);
	_MPCRecoverInterface.open = true;
	_MPCRecoverInterface.account = account;
	await storeUpdate(MPCRecoverInterface, _MPCRecoverInterface, { replace: true });
};

export class MPCRecovery {
	open: boolean = false;
	account: iAccountView3 = {} as iAccountView3;
	recoveryWalletAddress: string = '';

	startRecovery = async (auth = false) => {
		const payments = new Payments();
	//	await payments.resetWizard();
		const _MPCRecoverInterface = get(MPCRecoverInterface);
		const _PaymentsInterface = get(PaymentsStore);
		_PaymentsInterface.ui.settings.allowCreateTransaction = true;
		_PaymentsInterface.transaction.startRecovery = true;
		_PaymentsInterface.transaction.prefill = 100;
		_PaymentsInterface.transaction.fromAccountID = _MPCRecoverInterface.account.id;
		_PaymentsInterface.transaction.toAddress = _MPCRecoverInterface.recoveryWalletAddress;
		await storeUpdate(PaymentsStore, _PaymentsInterface, { replace: true });
		// _PaymentsInterface.transactionInput.fromCoin.coinCode = this.account.coins[0].coinCode;
		// _PaymentsInterface.transactionInput.fromCoin.network = this.account.coins[0].network;
		// _PaymentsInterface.transactionInput.toCoin.coinCode = this.account.coins[0].coinCode;
		// _PaymentsInterface.transactionInput.toCoin.network = this.account.coins[0].network;

		await payments.createTransaction(auth);
	};
}

export class MPCRecoveryAdmin {
	open: boolean = false;
	transactionID: number = 0;
	recovery: ServerAPI.MPC.mpcRecoveryDetails = {} as ServerAPI.MPC.mpcRecoveryDetails;

	startMPCRecoveryAdmin = async (transactionID: number, recovery: ServerAPI.MPC.mpcRecoveryDetails) => {
		const _MPCRecoverAdminInterface = get(MPCRecoverAdminInterface);
		_MPCRecoverAdminInterface.open = true;
		_MPCRecoverAdminInterface.transactionID = transactionID;
		_MPCRecoverAdminInterface.recovery = recovery;
		await storeUpdate(MPCRecoverAdminInterface, _MPCRecoverAdminInterface, { replace: true });
	};

	initiateAdminRecoveryProcess = async (key: string) => {
		try {
			const module = await import('$lib/services/mpcWallet/services/dataEncryptorService');
			const AES = new AesEncryptor();
			const dataEncryptorService = new module.DataEncryptorService();
			const _MPCRecoverAdminInterface = get(MPCRecoverAdminInterface);

			if (_MPCRecoverAdminInterface.recovery.admin1CompleteDate?.startsWith('000')) {
				const data = _MPCRecoverAdminInterface.recovery.data;
				const dataKey = data.split('\r\n')[0];
				const dataPair = data.split('\r\n')[1];
				// TODO: remove hardcode
				_MPCRecoverAdminInterface.recovery.admin1Key = key;
				const aesKey = await dataEncryptorService.decrypt(dataKey, _MPCRecoverAdminInterface.recovery.admin1Key);
				const decrypted = await AES.decrypt(aesKey, base64StringToArrayBuffer(dataPair)); //new Uint8Array(base64StringToArrayBuffer(dataPair))
				const decryptedtext = bigintConversion.bufToText(decrypted.plaintext);

				_MPCRecoverAdminInterface.recovery.admin1CompleteDate = new Date().toISOString();
				_MPCRecoverAdminInterface.recovery.data = decryptedtext;

				const request = await this.processTransactionRecovery(_MPCRecoverAdminInterface.transactionID, _MPCRecoverAdminInterface.recovery);
				return request;
			} else {
				// TODO: remove hardcode
				_MPCRecoverAdminInterface.recovery.admin2Key = key;
				const data = _MPCRecoverAdminInterface.recovery.data;
				const dataKey = data.split('\r\n')[0];
				const dataPair = data.split('\r\n')[1];
				const aesKey = await dataEncryptorService.decrypt(dataKey, _MPCRecoverAdminInterface.recovery.admin2Key);
				const decrypted = await AES.decrypt(aesKey, base64StringToArrayBuffer(dataPair)); //new Uint8Array(base64StringToArrayBuffer(dataPair))
				const sceletonKeyPair: string = bigintConversion.bufToText(decrypted.plaintext);
				console.log('%csrc\lib\components\MPC\services.ts:305 sceletonKeyPair', 'color: #007acc;', sceletonKeyPair);

				_MPCRecoverAdminInterface.recovery.admin2CompleteDate = new Date().toISOString();
				const request = await this.processTransactionRecovery(_MPCRecoverAdminInterface.transactionID, _MPCRecoverAdminInterface.recovery);

				return { key: sceletonKeyPair, transactionID: _MPCRecoverAdminInterface.transactionID };
			}
		} catch (error) {
			return false;
		}
	};

	processTransactionRecovery = async (transactionID: number, details: ServerAPI.MPC.mpcRecoveryDetails) => {
		const request = await fetch.POSTJSON('processTransactionRecovery', { transactionID, details });
		let res = false;
		if (request.ok) {
			res = true;
		}
		return res;
	};
}

export const MPCWalletCreateInterface = writable(new MPCGenerate());
export const MPCKeysExportInterface = writable(new MPCKeysExport());
export const MPCKeysImportInterface = writable(new MPCKeysImport());
export const MPCSystemInterface = writable(new MPCInterface());
export const MPCBulkInterface = writable(new MPCBulkClass());
export const MPCOperationalStepsInterface = writable(new MPCGenerateSteps());
export const MPCOperationalAdvancedStepsInterface = writable(new MPCGenerateAdvancedSteps());
export const MPCRecoverInterface = writable(new MPCRecovery());
export const MPCRecoverAdminInterface = writable(new MPCRecoveryAdmin());

// export const MPCImportPrivateKeyModal = async (account: iAccountView3) => {
// 	const _MPCSystemInterface = get(MPCSystemInterface);
// 	_MPCSystemInterface.signature.importKeyNeeded = true;
// 	_MPCSystemInterface.signature.signingRequestedByUser = false;
// 	_MPCSystemInterface.signature.signingItem._accountID = account.id;
// 	_MPCSystemInterface.signature.signingItem._accountName = account.name;
// 	await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
// };

export const MPCSystemInterfaceReset = async () => {
	await storeUpdate(MPCSystemInterface, new MPCInterface(), { replace: true });
	await storeUpdate(MPCBulkInterface, new MPCBulkClass(), { replace: true });
	await storeUpdate(MPCOperationalStepsInterface, new MPCGenerateSteps(), { replace: true });
	await storeUpdate(MPCOperationalAdvancedStepsInterface, new MPCGenerateAdvancedSteps(), { replace: true });
	await storeUpdate(MPCKeysImportMethodInterface, new MPCKeysImportMethod(), { replace: true });
	await storeUpdate(MPCMultipleTransactionsApprovalStore, new MPCMultipleTransactionsApprovalState(), { replace: true });
	await MPCSignProgressUIReset();

	const _pendingApprovalsInterface = get(pendingApprovalsInterface);
	_pendingApprovalsInterface.bulkSigningInProgress = false;
	await storeUpdate(pendingApprovalsInterface, _pendingApprovalsInterface, { replace: true });
};

export const MPCWalletCreateInterfaceReset = async () => {
	await storeUpdate(MPCWalletCreateInterface, new MPCGenerate(), { replace: true });
};

export class MPCKeyValidation {
	DashboardGroups = new DashboardGroups();
	mpcKeyValidationGetMessage = async (address: string) => {
		const _accountInformation = get(accountInformation);
		const customerID = _accountInformation.cid;
		const request = await fetch.POSTJSONSILENT('mpcKeyValidationGetMessage', { Address: address, CustomerID: customerID } satisfies ServerAPI.MPC.KeyValidationGetMessageRequestDto);
		let r: ServerAPI.MPC.TransactionSigningDetailsResponseDto | undefined;
		if (request.ok) {
			r = request.json();
		}
		return r;
	};

	mpcKeyValidationStartSigning = async (message: ServerAPI.MPC.TransactionSigningDetailsResponseDto | undefined, key: { imported: boolean; keyPair: { name: string; key: string; cid?: string } }) => {
		const _accountInformation = get(accountInformation);
		const customerID = _accountInformation.cid;
		if (message) {
			message.CustomerID = customerID;
		}
		const request = await fetch.POSTJSONSILENT('mpcKeyValidationStartSigning', message);

		const _MPCSystemInterface = get(MPCSystemInterface);
		_MPCSystemInterface.signature.signingInProgress = true;
		_MPCSystemInterface.signature.signingRequestedByUser = true;
		_MPCSystemInterface.signature.transactionID = 0;
		_MPCSystemInterface.signature.signingStartedWaitingTransactionDetails = true;

		// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
		const _MPCOperationalStepsInterface = get(MPCOperationalStepsInterface);
		_MPCOperationalStepsInterface.mpcLoaderTitle = 'Validating Your MPC Key';
		_MPCOperationalStepsInterface.prepareStepsActive = 1;
		_MPCOperationalStepsInterface.prepareStepsTotal = 2;
		_MPCOperationalStepsInterface.mpcSpecificActiveStepText = 'Preparing Transaction';
		await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
		// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS

		_MPCSystemInterface.signature.signingInProgress = true;
		_MPCSystemInterface.signature.signingStartedWaitingTransactionDetails = false;
		await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });

		await sleep(1000);

		let r: MpcWallet.Model.SignatureRecid[] | undefined;
		if (request.ok) {
			r = await this.mpcKeyValidationSign(message, key);
			_MPCSystemInterface.signature.signingInProgress = false;
			await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
		}
		return r;
	};

	mpcKeyValidationSign = async (message: ServerAPI.MPC.TransactionSigningDetailsResponseDto | undefined, key: { imported: boolean; keyPair: { name: string; key: string; cid?: string } }) => {
		if (!message) return;
		const module = await import('$lib/services/mpcWallet/services');
		const mpcWallet = new module.MpcWallet();
		const p: MpcWallet.Model.GenerateKeyParams = {
			shareCount: 3,
			threshold: 1,
			uuid: message.SessionUuid
		};

		const keyID = key.keyPair.name;
		try {
			const mpc = await mpcWallet.sign(p, message, keyID, '', key.keyPair);
			return mpc as MpcWallet.Model.SignatureRecid[];
		} catch (error) {
			return undefined;
		}
	};

	mpcKeyValidationFinishSigning = async (
		mpc: MpcWallet.Model.SignatureRecid[],
		message: ServerAPI.MPC.TransactionSigningDetailsResponseDto,
		account: iAccountView3 | undefined,
		saveAccount: boolean = true
	) => {
		let r = false;
		const _MPCSystemInterface = get(MPCSystemInterface);
		// prevents mpc loader to disapear before accounts is finalized
		_MPCSystemInterface.signature.signingInProgress = true;
		_MPCSystemInterface.signature.signingSuccess = false;
		await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });

		if (Array.isArray(mpc) && mpc.length > 0 && !(mpc[0] instanceof Response)) {
			const sig = mpc[0] ?? undefined;
			if (sig) {
				const prepSignature = `${paddedBigintToHex(sig.r)}${paddedBigintToHex(sig.s)}0${sig.recid}`;
				const finish = await fetch.POSTJSONSILENT('mpcKeyValidationFinishSigning', { TransactionId: 0, SessionUuid: message.SessionUuid, ExtSignature: prepSignature });
				if (finish.ok) {
					r = true;
					if (saveAccount) {
						if (r && account?.id) {
							const app = await getApp(account.appID, true);
							if (app) {
								let _accountInformation = get(accountInformation);
								if (!_accountInformation.uid) {
									await updatePermissions();
									_accountInformation = get(accountInformation);
								}
								const savedApp = await saveApp({ ...app, status: eStatus.Updated, coldStorageApproveBy: _accountInformation.uid });
								if (savedApp) {
									r = true;
									_MPCSystemInterface.signature.signingInProgress = false;
									_MPCSystemInterface.signature.signingSuccess = true;
									await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });

									await getAccounts({ cache: true, forceRerender: true, loader: true, forceNewCache: true });
									const dashboardGroups = new DashboardGroups();
									await dashboardGroups.initGroups();
								} else {
									r = false;
								}
							}
						} else {
							r = false;
						}
					} else {
						r = true;
					}

					_MPCSystemInterface.signature.signingInProgress = false;
					await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
				}
			}
		}
		return r;
	};
}

export class MPCKeyValidationService {
	open: boolean = false;
	account: iAccountView3 = {} as iAccountView3;
	keys: any[] = [];
	mpcKeyByClip: string = '';
	droppedFileEvent: any = undefined;
	signingInProgress: boolean = false;

	keyValidationFinished: boolean = false;
	keyValidationSuccess: boolean = false;

	init = async (account: iAccountView3, keys?: any[], trustDevice: boolean = false) => {
		this.open = true;
		this.account = account;
		let success = false;
		if (keys) {
			this.keys = keys;
			const importedByFile = Array.isArray(keys) && keys.length > 0 && keys[0]?.blob ? true : false;
			const _MPCKeysImport = new MPCKeysImport();
			const seekKey = account.coldStorageID;
			const r = await _MPCKeysImport.processKey({ keys: keys, seekKey: seekKey, importedByFile: importedByFile, storeKey: trustDevice });

			if (r.keyMatch) {
				try {
					const MPCKeyValidationService = new MPCKeyValidation();
					await recurringModals.hellobar_success({ open: true, type: 'success', title: 'Key Matched', message: `Proceeding with validation` });
					// this.signingInProgress = true;
					// await storeUpdate(MPCKeyValidationStore, this, { replace: true });
					const message = await MPCKeyValidationService.mpcKeyValidationGetMessage(account.address ?? '');
					const start = await MPCKeyValidationService.mpcKeyValidationStartSigning(message, { imported: r.imported, keyPair: r.keyPair });
					if (!start || !message) {
						success = false;
					} else {
						if (Array.isArray(start) && !start[0]?.r) {
							return (success = false);
						}
						const finish = await MPCKeyValidationService.mpcKeyValidationFinishSigning(start, message, account, false);
						if (finish) {
							success = true;
						} else {
							success = false;
						}
					}
				} catch (error) {
					success = false;
				}
			} else {
				success = false;
			}

			this.keyValidationFinished = true;
			if (success) {
				this.keyValidationSuccess = true;
			} else {
				this.keyValidationSuccess = false;
			}
			await storeUpdate(MPCKeyValidationStore, this, { replace: true });
		} else {
			await storeUpdate(MPCKeyValidationStore, this, { replace: true });
		}

		if (success) {
			// if account.coldStorageID is empty, saveApp
			if (!account.coldStorageApproveBy) {
				const _accountInformation = get(accountInformation);
				const app = await getApp(account.appID, true);
				if (app) {
					const savedApp = await saveApp({ ...app, status: eStatus.Updated, coldStorageApproveBy: _accountInformation.uid });
					if (savedApp) {
						await getAccounts({ cache: true, forceRerender: true, loader: true, forceNewCache: true });
						const dashboardGroups = new DashboardGroups();
						await dashboardGroups.initGroups();
					}
				}
			}
		}
	};

	reset = async (close: boolean = true, account?: iAccountView3 | undefined) => {
		const _MPCKeyValidationStore = new MPCKeyValidationService();
		_MPCKeyValidationStore.open = !close;
		if (_MPCKeyValidationStore.open && account) {
			_MPCKeyValidationStore.account = account;
		}
		await storeUpdate(MPCKeyValidationStore, _MPCKeyValidationStore, { replace: true });
	};
}

export const MPCKeyValidationStore = writable(new MPCKeyValidationService());

// export const MPCRUseRequestSignature = async (account: iAccountView3) => {
// 	const _MPCSystemInterface = get(MPCSystemInterface);
// 	_MPCSystemInterface.signature.importKeyNeeded = true;
// 	_MPCSystemInterface.signature.signingRequestedByUser = true;
// 	_MPCSystemInterface.signature.signingItem._accountID = account.id;
// 	_MPCSystemInterface.signature.signingItem._accountName = account.name;
// 	await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
// };

export class MPCKeyTransferState {
	open: boolean = false;
	account: iAccountView3 = {} as iAccountView3;
	key: string = '';
	password: string = '';

	init = async (account: iAccountView3) => {
		this.open = true;
		this.account = account;
		await storeUpdate(MPCKeyTransferStore, this, { replace: true });
	};
}
export const MPCKeyTransferStore = writable(new MPCKeyTransferState());

export class MPCMultipleTransactionsApprovalState {
	open: boolean = false;
	details: ServerAPI.MPC.TransactionSigningDetailsResponseDto = {} as ServerAPI.MPC.TransactionSigningDetailsResponseDto;

	init = async (details: ServerAPI.MPC.TransactionSigningDetailsResponseDto) => {
		this.open = true;
		this.details = details;
		await storeUpdate(MPCMultipleTransactionsApprovalStore, this, { replace: true });
	};
}
export const MPCMultipleTransactionsApprovalStore = writable(new MPCMultipleTransactionsApprovalState());
export const MPCMultipleTransactionsApprovalStoreReset = async () => {
	await storeUpdate(MPCMultipleTransactionsApprovalStore, new MPCMultipleTransactionsApprovalState(), { replace: true });
};
