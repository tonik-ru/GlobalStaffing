import Storage from '../utilities/storage';
import { writable, get } from 'svelte/store';
import { KeygenClient } from './services/keygenClient';
import { sleep } from '../utilities/general';
import * as bigintConversion from 'bigint-conversion';
import { accountInformation, storeUpdate } from '../utilities/stores';
import { SigningClient } from './services/signingClient';
import { arrayBufferToBase64, base64ToUint8Array, hexStringToArrayBuffer } from '../utilities/converter';
import { AesEncryptor } from './services/aesEncryptor';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { cancelMPCSignature } from '$lib/components/Transactions/services';
import { ErrorModalAdd } from '$lib/components/elements/services';
import { MPCSystemInterface } from '$lib/components/MPC/services';

export const sharesList: Writable<any[]> = writable([]);
export const keysList: Writable<MpcWallet.Model.PartyKeyPair[]> = writable([]);
export const localSigs: Writable<MpcWallet.Model.SignatureRecid[]> = writable([]);
export const signVerifyList: Writable<object> = writable({});
export const signVerify2List: Writable<any[]> = writable([]);
export const signVerify1List: Writable<any[]> = writable([]);
export const signVerify0List: Writable<any[]> = writable([]);

export const keygenDict1: Writable<object> = writable({});
export const keygenDict2: Writable<object> = writable({});

const storage = new Storage();
const AES = new AesEncryptor();
const recurringModals = new RecurringModals();
export class MpcWallet {
	serviceFactory = {
		services: {},
		registerSingletonService(name, factory) {
			this.services[name] = factory();
		},
		getService(name) {
			return this.services[name];
		}
	};

	createMPCWallet = async (p: MpcWallet.Model.GenerateKeyParams) => {
		try {
			this.resetLists();
			const partyKey = await this.createKeyGenClientWorker(p);
			if (partyKey instanceof Response) {
				return partyKey;
			}
			let k: MpcWallet.Model.PartyKeyPair[] = get(keysList);
			while (k.length < 1) {
				await sleep(1000);
				k = get(keysList);
			}
			const keys = await this.storeKeys(k, p, true, true, false);
			await storeUpdate(keysList, []);
			return keys;
		} catch (error) {
			throw error;
		}
	};

	sign = async (
		p: MpcWallet.Model.GenerateKeyParams,
		r: ServerAPI.MPC.TransactionSigningDetailsResponseDto,
		keyID: string,
		recoveryKey?: string,
		keyPair?: { name: string; key: string; cid?: string }
	) => {
		this.resetLists();
		const partyNums = [3];

		let uuids = [p.uuid];

		for (let i = 0; i < 1; i++) {
			const k = partyNums[i];
			let messageBytes: Uint8Array | Uint8Array[] = [];
			if (Array.isArray(r.MessagesToSign) && r.MessagesToSign.length) {
				messageBytes = r.MessagesToSign.map((m) => hexStringToArrayBuffer(m.Message));
				uuids = r.MessagesToSign.map((m) => m.Uuid);
			} else {
				messageBytes = hexStringToArrayBuffer(r.MessageToSign);
			}
			try {
				const sign = await this.signMessageWorker(uuids, k, keyID, messageBytes, r.TransactionId, recoveryKey, keyPair);
				if (Array.isArray(sign) && sign.length && sign[0] instanceof Response && sign[0].status === 408) {
					return sign[0];
				}
			} catch (error) {
				await cancelMPCSignature(r.TransactionId, false);
				throw error;
			}
		}

		let ls: MpcWallet.Model.SignatureRecid[] = get(localSigs);
		while (ls.length < 0) {
			await sleep(1000);
			ls = get(localSigs);
		}

		const _ls = ls;
		await storeUpdate(localSigs, []);
		console.log(`🗝️ Signed`, _ls);

		return _ls;
	};

	test3_GenKeys = async () => {
		const p: MpcWallet.Model.GenerateKeyParams = {
			shareCount: 3,
			threshold: 1,
			uuid: crypto.randomUUID()
		};

		this.resetLists();

		for (let i = 0; i < p.shareCount; i++) {
			// tasks.push(await this.createKeyGenClientWorker(p));
			setTimeout(
				() => {
					this.createKeyGenClientWorker(p, i);
				},
				1 + i * 1000
			);
		}

		let k: MpcWallet.Model.PartyKeyPair[] = get(keysList);
		while (k.length < 3) {
			await sleep(1000);
			k = get(keysList);
		}

		await this.storeKeys(k, p, true, true, false);

		return k;
	};

	test4_Sign = async () => {
		this.resetLists();

		const p: MpcWallet.Model.GenerateKeyParams = {
			shareCount: 3, // set back to 3!
			threshold: 1, // set back to 1!
			uuid: crypto.randomUUID()
		};
		const partyNums = [1, 3]; // change back to [1, 3]

		for (let i = 0; i <= p.threshold; i++) {
			const k = partyNums[i];
			setTimeout(
				() => {
					const message = bigintConversion.textToBuf('12345678901234567890123456789012');
					this.signMessageWorker([p.uuid], k, 'e85eb127-a32f-43d6-b697-1f2878d008ba', new Uint8Array(message), 1234);
				},
				1 + i * 1000
			);
		}

		let ls: MpcWallet.Model.SignatureRecid[] = get(localSigs);
		while (ls.length < 2) {
			await sleep(1000);
			ls = get(localSigs);
		}

		console.log(`🗝️ Signed`, ls);

		return ls;
	};

	createKeyTry = 0;
	createKeyGenClientWorker = async (p: MpcWallet.Model.GenerateKeyParams, i?) => {
		try {
			this.createKeyTry += 1;
			const kgs = new KeygenClient();
			const partyKeys = await kgs.generateKeypairs(p);

			if (partyKeys instanceof Response) {
				this.createKeyTry = 99;
				return partyKeys;
			}

			if (i !== undefined) {
				console.log(`🗝️ Party Key ${i + 1}`, partyKeys, p.uuid);
			}

			const k: MpcWallet.Model.PartyKeyPair[] = get(keysList);
			k.push(partyKeys);
			if (k.length) {
				this.createKeyTry = 0;
			}
			this.resetLists();
			return partyKeys;
		} catch (error) {
			if (this.createKeyTry < 3) {
				await this.createKeyGenClientWorker(p, i);
			} else {
				const errorMessage = error instanceof Error ? error.message : String(error);
				let errorDetails = '';
				if (error instanceof Error) {
					errorDetails = {
						message: error.message,
						name: error.name,
						stack: error.stack, // This contains the full stack trace!
						// Custom properties if it's a custom error
						...(error as any)
					};
					errorDetails = JSON.stringify(errorDetails);
				}
				ErrorModalAdd({
					id: 'mpc-wallet-creation-error',
					title: 'Problem Creating Your Wallet',
					message: `${errorMessage}.`,
					details: errorDetails,
					trace: 'Service mpcWallet - L195',
					critical: true
				});
				// recurringModals.error({ title: 'Problem Creating Your Wallet', text: 'There was a problem creating your wallet. Please try again.', onCloseRun: () => window.location.reload() });
				throw error;
			}
		}
	};

	signMessageWorker = async (
		uuid: string[],
		partyNum: number,
		keyID: string,
		message: Uint8Array | Uint8Array[],
		transactionID: number,
		recoveryKey?: string,
		keyPair?: { name: string; key: string; cid?: string }
	) => {
		let storedKey;
		if (recoveryKey) {
			storedKey = JSON.parse(recoveryKey);
		} else {
			const key = `partyKeys-${partyNum}-${keyID}`;
			try {
				storedKey = await this.grabKeys(partyNum, keyID, true, keyPair);
			} catch (error) {
				await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Private key not found. Please try again using the correct key.' });
				throw error;
			}
			if (typeof storedKey === 'string') {
				var base64regex = /^([0-9a-zA-Z+/]{4})*(([0-9a-zA-Z+/]{2}==)|([0-9a-zA-Z+/]{3}=))?$/;
				const isBase64 = base64regex.test(storedKey);
				if (isBase64) {
					storedKey = await this.decompressKey_LZMA(storedKey);
				}
				storedKey = JSON.parse(storedKey);
			}
		}
		let signingAttempt = 0;

		// quick key validity check
		let validKey = false;
		if (storedKey && Array.isArray(storedKey.VssSchemes) && storedKey.VssSchemes[0].Parameters !== undefined) {
			validKey = true;
		}
		if (!validKey) {
			signingAttempt = 99;
			return 'Invalid Key';
		}

		const messageBytes = Array.isArray(message) ? message : [message];

		if (storedKey && typeof storedKey !== 'string') {
			let signed: MpcWallet.Model.SignatureRecid[] = [];
			for (let i = 0; i < messageBytes.length; i++) {
				const smInput: MpcWallet.Model.SignMessageInput = {
					uuid: uuid[i],
					message: messageBytes[i],
					partyKeyPair: storedKey,
					_messages: messageBytes,
					_messageIndex: i
				};
				const sign = new SigningClient();
				let _signed: MpcWallet.Model.SignatureRecid | Response = {} as MpcWallet.Model.SignatureRecid;
				while (signingAttempt < 1) {
					try {
						if (signingAttempt > 0) {
							await sleep(1000);
						}
						_signed = await sign.signMessage(smInput);
						if (_signed instanceof Response && (_signed.error || _signed.status === 408)) {
							signingAttempt = 99;
							sign.signupData = {} as MpcWallet.Dealer.PartySignupDto;
						}
						break;
					} catch (error) {
						signingAttempt += 1;
						console.log('%csrc\lib\services\mpcWallet\services.ts:203 signingAttempt', 'color: #007acc;', signingAttempt);
						if (error === 'Server Error') {
							signingAttempt = 99;
							sign.signupData = {} as MpcWallet.Dealer.PartySignupDto;
							return 'Server Error';
						}
						if (signingAttempt >= 4) {
							sign.signupData = {} as MpcWallet.Dealer.PartySignupDto;
							const errorMessage = error instanceof Error ? error.message : String(error);
							let errorDetails = '';
							if (error instanceof Error) {
								errorDetails = {
									message: error.message,
									name: error.name,
									stack: error.stack, // This contains the full stack trace!
									// Custom properties if it's a custom error
									...(error as any)
								};
								errorDetails = JSON.stringify(errorDetails);
							}
							ErrorModalAdd({
								id: 'mpc-wallet-signing-error',
								title: 'There was a problem signing your transaction. Please try again or contact support.',
								message: `${errorMessage}.`,
								details: errorDetails,
								trace: 'Service mpcWallet - L259',
								critical: false
							});
							throw error;
						}
					}
				}
				sign.signupData = {} as MpcWallet.Dealer.PartySignupDto;
				signed.push(_signed as MpcWallet.Model.SignatureRecid);
			}
			const ls: MpcWallet.Model.SignatureRecid[] = get(localSigs);
			ls.push(...signed);
			this.resetLists();
			return signed;
		} else {
			await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Key not found', message: `${keyID ?? recoveryKey}` });
			throw new Error(`Key not found ${keyID ?? recoveryKey}`);
		}
	};

	storeKeys = async (keys: MpcWallet.Model.PartyKeyPair[], p: MpcWallet.Model.GenerateKeyParams, compress: boolean, encode: boolean, storeLocal: boolean) => {
		const r: { key: string; value: string }[] = [];
		for (let key of keys) {
			const name = `partyKeys-3-${p.uuid}`;
			let value = JSON.stringify(key, replacer);
			console.log(`%csrc\lib\services\mpcWallet\services.ts:203 ${name}`, 'color: #007acc;', value);
			// ORDER IS IMPORTANT! Compress first, then encode
			if (compress) {
				value = await this.compressKey_LZMA(value);
			}
			if (encode) {
				value = await this.encryptKeyLocal(value);
			}
			if (storeLocal) {
				storage.set(name, value);
				storage.setLocalForage(name, value);
			}
			r.push({ key: name, value: value });
		}
		return r;
	};

	grabKeys = async (partyNum: number, keyID: string, parse = true, keyPair?: { name: string; key: string; cid?: string }) => {
		const key = `partyKeys-3-${keyID}`;
		let storedKey: string | null = keyPair?.key ? keyPair.key : storage.get(key);
		if (!storedKey) {
			storedKey = await storage.getLocalForage(key);
			if (storedKey) {
				storage.set(key, storedKey);
			}
		}
		let partyKey: MpcWallet.Model.PartyKeyPair | string = '';
		if (storedKey) {
			const _mpcSystemInterface = get(MPCSystemInterface);
			const useCID = _mpcSystemInterface.signature.approvalObject?.customerID || keyPair?.cid;
			storedKey = await this.decryptKeyLocal(storedKey, useCID ? String(useCID) : undefined);
			storedKey = await this.decompressKey_LZMA(storedKey);
			partyKey = parse ? (JSON.parse(storedKey) as MpcWallet.Model.PartyKeyPair) : (storedKey as string);
			return partyKey;
		} else {
			throw new Error(`Key not found: ${key}`);
		}
	};

	grabKeysTest = async (partyNum: number, keyID: string, parse = true, keyPair?: { name: string; key: string; cid?: string }, cKey?: string) => {
		const key = `partyKeys-3-${keyID}`;
		let storedKey: string | null = keyPair?.key ? keyPair.key : storage.get(key);
		let partyKey: MpcWallet.Model.PartyKeyPair | string = '';
		if (storedKey) {
			debugger;
			const useCID = cKey ? cKey : keyPair?.cid;
			storedKey = await this.decryptKeyLocal(storedKey, useCID ? String(useCID) : undefined);
			storedKey = await this.decompressKey_LZMA(storedKey);
			partyKey = parse ? (JSON.parse(storedKey) as MpcWallet.Model.PartyKeyPair) : (storedKey as string);
			return partyKey;
		} else {
			throw new Error(`Key not found: ${key}`);
		}
	};

	compressKey_LZMA = async (key: string): Promise<string> => {
		try {
			const lzma_module: any = await import('lzma-web/dist/lzma_worker');
			const LZMA = typeof Worker ? lzma_module.LZMA_WORKER : lzma_module.LZMA;
			const compressed = await lzma_module.compress(key, 9);
			const compressedString = bigintConversion.bigintToBase64(bigintConversion.bufToBigint(new Uint8Array(compressed)));
			return compressedString;
		} catch (error) {
			return key;
		}
	};

	decompressKey_LZMA = async (key: Uint8Array | string): Promise<string> => {
		if (typeof key === 'string') {
			key = base64ToUint8Array(key);
		}
		const lzma_module = await import('lzma-web/dist/lzma_worker');
		const LZMA = typeof Worker ? lzma_module.LZMA_WORKER : lzma_module.LZMA;
		const decompressed = (await LZMA.decompress(key)) as string;
		return decompressed;
	};

	encryptKeyLocal = async (message: string) => {
		if (!message) {
			throw new Error('Key is required');
		}
		const _accountInformation = get(accountInformation);
		const encoded = await AES.encryptKey(message, String(_accountInformation.cid));
		const encodedString = arrayBufferToBase64(encoded);
		return encodedString;
	};

	encryptKeyLocalWithCid = async (message: string, cid: string) => {
		if (!message) {
			throw new Error('Key is required');
		}
		if (!cid) {
			throw new Error('CID is required');
		}
		const encoded = await AES.encryptKey(message, String(cid));
		const encodedString = arrayBufferToBase64(encoded);
		return encodedString;
	};

	encryptKeyWithCid = async (value: string, cid: string, compress: boolean = true, encode: boolean = true) => {
		let result = value;
		if (compress) {
			result = await this.compressKey_LZMA(result);
		}
		if (encode) {
			result = await this.encryptKeyLocalWithCid(result, cid);
		}
		return result;
	};

	encryptKeyForExport = async (key: string, uuid: string, cid: string, compress: boolean = true, encode: boolean = true) => {
		if (!uuid) {
			throw new Error('Key ID is required');
		}
		let value = key;
		try {
			value = JSON.stringify(JSON.parse(key), replacer);
		} catch {}
		const name = `partyKeys-3-${uuid}`;
		if (compress) {
			value = await this.compressKey_LZMA(value);
		}
		if (encode) {
			value = await this.encryptKeyLocalWithCid(value, cid);
		}
		return `${name}~~!ii!~~${cid}~~!!!!~~${value}~~????~~`;
	};

	decryptKeyLocal = async (message: string, cid?: string) => {
		if (!message) {
			throw new Error('Key is required');
		}
		let c = '';
		if (!cid) {
			const _accountInformation = get(accountInformation);
			c = String(_accountInformation.cid);
		} else {
			c = cid;
		}
		const decoded = await AES.decryptKey(message, String(c));
		// const fixedKey = message.replace(keyPart, decoded);
		return decoded;
	};

	resetLists = () => {
		sharesList.set([]);
		signVerify0List.set([]);
		signVerifyList.set([]);
		signVerify1List.set([]);
		signVerify2List.set([]);
		keygenDict1.set({});
		keygenDict2.set({});
	};

	grabKeyTest = async () => {
		const key = (await this.grabKeys(3, '8b3670ad-6926-41ef-8fd8-f3dfe07fb155', false)) as string;
		let reconstructed = await this.decryptKeyLocal(key);
		reconstructed = await this.decompressKey_LZMA(reconstructed);
		console.log('%csrc\lib\services\mpcWallet\services.ts:293 reconstructed', 'color: #007acc;', reconstructed);

		// console.log('%csrc\lib\services\mpcWallet\services.ts:279 key', 'color: #007acc;', key);
		// const uncompressed = await this.decompressKey_LZMA(key);
		// console.log('%csrc\lib\services\mpcWallet\services.ts:282 uncompressed', 'color: #007acc;', uncompressed);
		// const decoded = await this.decryptKeyLocal(uncompressed);
		// console.log('%csrc\lib\services\mpcWallet\services.ts:279 decoded', 'color: #007acc;', decoded);

		// let repackTest = await this.encryptKeyLocal(decoded);
		// repackTest= await this.compressKey_LZMA(repackTest);
		// console.log('%csrc\lib\services\mpcWallet\services.ts:279 repackTest', 'color: #007acc;', repackTest);
	};
}

function replacer(key, value) {
	if (typeof value === 'bigint') {
		return bigintConversion.bigintToHex(value);
	} else {
		return value;
	}
}
