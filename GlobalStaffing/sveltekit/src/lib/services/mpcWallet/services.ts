import Storage from '../utilities/storage';
import { writable, get } from 'svelte/store';
import { KeygenClient } from './services/keygenClient';
import { sleep } from '../utilities/general';
import * as bigintConversion from 'bigint-conversion';
import { accountInformation, storeUpdate } from '../utilities/stores';
import * as paillierBigint from 'paillier-bigint';
import { BigInteger } from './services/bigInt';
import { SigningClient } from './services/signingClient';
import { arrayBufferToBase64, base64ToUint8Array, bigintToUint8Array, hexStringToArrayBuffer, hex2bin } from '../utilities/converter';
import { AesEncryptor } from './services/aesEncryptor';
import { MPCKeysExport } from '$lib/components/MPC/services';
import { RecurringModals } from '$lib/components/modals/recurringModals';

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
			const partyKey = this.createKeyGenClientWorker(p);
	
			let k:MpcWallet.Model.PartyKeyPair[] = get(keysList);
			while (k.length < 1) {
				await sleep(1000);
				k = get(keysList);
			}
			const keys = await this.storeKeys(k, p, true, true);
			await storeUpdate(keysList, [])
			return keys;
		} catch (error) {
			throw new Error(`Error creating MPC Wallet: ${error}`);
		}
	}

	
	sign = async (p: MpcWallet.Model.GenerateKeyParams, r:ServerAPI.MPC.TransactionSigningDetailsResponseDto, keyID:string) => {
		this.resetLists();
		const partyNums = [3]; // change back to [1, 3]

		for (let i = 0; i < 1; i++) {
			const k = partyNums[i];
			const messageBytes = hexStringToArrayBuffer(r.MessageToSign)// bigintToUint8Array(messageBytes_bigint);
			await this.signMessageWorker(p.uuid, k, keyID, messageBytes );
			// setTimeout(() => {
				
			// }, 1 + i * 1000);
		}

		let ls:MpcWallet.Model.SignatureRecid[] = get(localSigs);
		while (ls.length < 0) {
			await sleep(1000);
			ls = get(localSigs);
		}

		console.log(`🗝️ Signed`, ls);

		return ls;
	}

	test3_GenKeys = async () => {
		const p: MpcWallet.Model.GenerateKeyParams = {
			shareCount: 3,
			threshold: 1,
			uuid: crypto.randomUUID()
		};

		this.resetLists();

		for (let i = 0; i < p.shareCount; i++) {
			// tasks.push(await this.createKeyGenClientWorker(p));
			setTimeout(() => {
				this.createKeyGenClientWorker(p, i)
			}, 1 + i * 1000);
		}

		let k:MpcWallet.Model.PartyKeyPair[] = get(keysList);
		while (k.length < 3) {
			await sleep(1000);
			k = get(keysList);
		}

		await this.storeKeys(k, p, true, true);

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
			setTimeout(() => {
				const message = bigintConversion.textToBuf("12345678901234567890123456789012");
				this.signMessageWorker(p.uuid, k, "e85eb127-a32f-43d6-b697-1f2878d008ba", new Uint8Array(message) );
			}, 1 + i * 1000);
		}

		let ls:MpcWallet.Model.SignatureRecid[] = get(localSigs);
		while (ls.length < 2) {
			await sleep(1000);
			ls = get(localSigs);
		}

		console.log(`🗝️ Signed`, ls);

		return ls;

	}

	createKeyTry = 0;
	createKeyGenClientWorker = async (p: MpcWallet.Model.GenerateKeyParams, i?) => {
		try {
			this.createKeyTry += 1;
			const kgs = new KeygenClient();
			const partyKeys = await kgs.generateKeypairs(p);
	
			if (i !== undefined) {
				console.log(`🗝️ Party Key ${i+1}`, partyKeys, p.uuid);
			}
	
			const k:MpcWallet.Model.PartyKeyPair[] = get(keysList);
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
				recurringModals.error({title: "Problem Creating Your Wallet", text: "There was a problem creating your wallet. Please try again.", onCloseRun: () => window.location.reload()});
				throw new Error(`Error creating keygen client: ${error}`);
			}
		}
	};

	signMessageWorker = async (uuid:string, partyNum:number, keyID: string, message:Uint8Array) => {
		const key = `partyKeys-${partyNum}-${keyID}`;
		let storedKey = await this.grabKeys(partyNum, keyID);
		if (typeof storedKey === "string") {
			var base64regex = /^([0-9a-zA-Z+/]{4})*(([0-9a-zA-Z+/]{2}==)|([0-9a-zA-Z+/]{3}=))?$/;
			const isBase64 = base64regex.test(storedKey);
			if (isBase64) {
				storedKey = await this.decompressKey_LZMA(storedKey);
			}
			storedKey = JSON.parse(storedKey);
		}

		// const storedKey = storage.get(key);
		if (storedKey && typeof storedKey !== "string") {
			const smInput:MpcWallet.Model.SignMessageInput = {
				uuid: uuid,
				message: message,
				partyKeyPair: storedKey
			}
			const string = storedKey.PartyKeys.dk;

			// const lambda = bigintConversion.base64ToBigint(string.split("<Lambda>")[1].split("</Lambda>")[0]);
			// const mu = bigintConversion.base64ToBigint(string.split("<Mu>")[1].split("</Mu>")[0]);
			// const n = bigintConversion.base64ToBigint(string.split("<N>")[1].split("</N>")[0]);
			// const g = bigintConversion.base64ToBigint(string.split("<G>")[1].split("</G>")[0]);
			// const publicKey: paillierBigint.PublicKey = new paillierBigint.PublicKey(n,g)
			// const pEnc = new paillierBigint.PublicKey(n,g);
			// const privateKey: paillierBigint.PrivateKey = new paillierBigint.PrivateKey(lambda, mu, publicKey);
			// const msg = new Uint8Array(bigintConversion.textToBuf("test message to encrypt"));
			// const encMsg = pEnc.encrypt(bigintConversion.bufToBigint(msg));
			// // const encMsg_byte = new Uint8Array(bigintConversion.bigintToBuf(encMsg));
			// const msg2InputBytes = bigintConversion.bufToBigint(bigintConversion.textToBuf("some other"));
			// const msg2 = pEnc.plaintextAddition(encMsg, msg2InputBytes);
			// const decMsg = privateKey.decrypt(encMsg);
			// const decMsg2 = privateKey.decrypt(msg2);

			const sign = new SigningClient();
			const signed = await sign.signMessage(smInput);

			const ls:MpcWallet.Model.SignatureRecid[] = get(localSigs);
			ls.push(signed);

			this.resetLists();
			return signed;

		} else {
			throw new Error(`Key not found: ${key}`);
		}
	}

	storeKeys = async (keys:MpcWallet.Model.PartyKeyPair[], p: MpcWallet.Model.GenerateKeyParams, compress:boolean, encode:boolean) => {
		const r:{key:string,value:string}[] = [];
		for (let key of keys) {
			const name = `partyKeys-${key.PartyNum}-${p.uuid}`;
			let value = JSON.stringify(key, replacer);
			console.log(`%csrc\lib\services\mpcWallet\services.ts:203 ${name}`, 'color: #007acc;', value);
			// ORDER IS IMPORTANT! Compress first, then encode
			if (compress) {
				value = await this.compressKey_LZMA(value);
			}
			if (encode) {
				value = await this.encryptKeyLocal(value);
			}
			storage.set(name, value);
			storage.setLocalForage(name, value);
			r.push({key: name, value: value});
		}
		return r;
	}

	grabKeys = async (partyNum:number, keyID: string, parse=true) => {
		const key = `partyKeys-${partyNum}-${keyID}`;
		let storedKey:string|null = storage.get(key);
		if (!storedKey) {
			storedKey = await storage.getLocalForage(key);
			if (storedKey) {
				storage.set(key, storedKey);
			}
		}
		let partyKey:MpcWallet.Model.PartyKeyPair | string = "";
		if (storedKey) {
			storedKey = await this.decryptKeyLocal(storedKey);
			storedKey = await this.decompressKey_LZMA(storedKey);
			partyKey = parse ? JSON.parse(storedKey) as MpcWallet.Model.PartyKeyPair : storedKey as string;
			return partyKey;
		} else {
			throw new Error(`Key not found: ${key}`);
		}
	}

	compressKey_LZMA = async (key:string): Promise<string> => {
		try {
			const lzma_module:any = (await import('lzma-web/dist/lzma_worker'));
			const LZMA = typeof Worker ? lzma_module.LZMA_WORKER : lzma_module.LZMA;
			const compressed = await lzma_module.compress(key, 9);
			const compressedString = bigintConversion.bigintToBase64(bigintConversion.bufToBigint(new Uint8Array(compressed)));
			return compressedString;
		} catch (error) {
			return key
		}
	}

	decompressKey_LZMA = async (key:Uint8Array|string): Promise<string> => {
		if (typeof key === "string") {
			key = base64ToUint8Array(key)
		}
		const lzma_module = (await import('lzma-web/dist/lzma_worker'));
		const LZMA = typeof Worker ? lzma_module.LZMA_WORKER : lzma_module.LZMA ;
		const decompressed = await LZMA.decompress(key) as string;
		return decompressed
	}

	encryptKeyLocal = async (message:string) => {
		if (!message) {
			throw new Error("Key is required");
		}
		const _accountInformation = get(accountInformation);
		const encoded = await AES.encryptKey(message, String(_accountInformation.cid))
		const encodedString = arrayBufferToBase64(encoded);
		return encodedString;
	}

	decryptKeyLocal = async (message:string) => {
		if (!message) {
			throw new Error("Key is required");
		}
		const _accountInformation = get(accountInformation);
		const decoded = await AES.decryptKey(message, String(_accountInformation.cid));
		// const fixedKey = message.replace(keyPart, decoded);
		return decoded;
	}

	resetLists = () => {
		sharesList.set([]);
		signVerify0List.set([]);
		signVerifyList.set([]);
		signVerify1List.set([]);
		signVerify2List.set([]);
		keygenDict1.set({});
		keygenDict2.set({});
	}

	grabKeyTest = async () => {
		const key = await this.grabKeys(3, "8b3670ad-6926-41ef-8fd8-f3dfe07fb155", false) as string;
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
	}
}

function replacer(key, value) {
	if (typeof value === 'bigint') {
		return bigintConversion.bigintToHex(value);
	} else {
		return value;
	}
}

// function toHexString(byteArray) {
//     return Array.from(byteArray, byte => {
//         return ('0' + (byte & 0xFF).toString(16)).slice(-2);
//     }).join(' ');
// }
