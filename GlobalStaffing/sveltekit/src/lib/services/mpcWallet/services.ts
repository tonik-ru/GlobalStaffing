import Storage from '../utilities/storage';
import { writable, get } from 'svelte/store';
import { KeygenClient } from './services/keygenClient';
import { sleep } from '../utilities/general';
import * as bigintConversion from 'bigint-conversion';
import BN from 'bn.js';
import { accountInformation } from '../utilities/stores';
import * as paillierBigint from 'paillier-bigint';
import { BigInteger } from './services/bigInt';
import { SigningClient } from './services/signingClient';
import LZString from 'lz-string';
import { arrayBufferToBase64, base64ToUint8Array, bigintToUint8Array } from '../utilities/converter';
import { AesEncryptor } from './services/aesEncryptor';
import lzma from 'lzma/src/lzma_worker';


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
const BI = new BigInteger();
const AES = new AesEncryptor();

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

// 	async test3_GenKeys_workers() {
//         const p: MpcWallet.Model.GenerateKeyParams = {
//             shareCount: 3,
//             threshold: 1,
//             uuid: crypto.randomUUID()
//         };

//         keysList.set([]);

//         // const worker = new Worker('../src/lib/services/mpcWallet/keygenWorker.js');
// 		// const worker = new Worker();

// debugger
//         // worker.onmessage = (event) => {
//         //     const { result, index } = event.data;
//         //     console.log(`Received from worker ${index}:`, result);

//         //     let k: MpcWallet.Model.PartyKeyPair[] = get(keysList);
//         //     k.push(result);  // Assuming result is the key pair
//         //     keysList.set(k);  // Update Svelte store
//         // };

//         // worker.onerror = (error) => {
//         //     console.error('Worker error:', error);
//         // };

//         // for (let i = 0; i < p.shareCount; i++) {
//         //     worker.postMessage({ p, index: i});
//         //     await sleep(100); // To stagger the requests slightly
//         // }

//         let k: MpcWallet.Model.PartyKeyPair[] = get(keysList);
//         while (k.length < p.shareCount) {
//             await sleep(1000);
//             k = get(keysList);
//         }

//         // Assume storeKeys is defined elsewhere
//         this.storeKeys(k, p);
//         // worker.terminate();  // Clean up the worker

//         return k;
//     }

	test3_GenKeys = async () => {
		const p: MpcWallet.Model.GenerateKeyParams = {
			shareCount: 3,
			threshold: 1,
			uuid: crypto.randomUUID()
		};

		// const tasks: any[] = [];
		sharesList.set([]);
		signVerify0List.set([]);
		signVerifyList.set([]);
		signVerify1List.set([]);
		signVerify2List.set([]);
		keygenDict1.set({});
		keygenDict2.set({});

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

		this.storeKeys(k, p, true, true);

		return k;

	};

	test4_Sign = async () => {
		sharesList.set([]);
		signVerify0List.set([]);
		signVerifyList.set([]);
		signVerify1List.set([]);
		signVerify2List.set([]);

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

	createKeyGenClientWorker = async (p: MpcWallet.Model.GenerateKeyParams, i) => {
		const kgs = new KeygenClient();
		const partyKeys = await kgs.generateKeypairs(p);

		console.log(`🗝️ Party Key ${i+1}`, partyKeys, p.uuid);

		const k:MpcWallet.Model.PartyKeyPair[] = get(keysList);
		k.push(partyKeys);

		return partyKeys;
	};

	signMessageWorker = async (uuid:string, partyNum:number, keyID: string, message:Uint8Array) => {
		const key = `partyKeys-${partyNum}-${keyID}`;
		let storedKey = this.grabKeys(partyNum, keyID);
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

			const lambda = bigintConversion.base64ToBigint(string.split("<Lambda>")[1].split("</Lambda>")[0]);
			const mu = bigintConversion.base64ToBigint(string.split("<Mu>")[1].split("</Mu>")[0]);
			const n = bigintConversion.base64ToBigint(string.split("<N>")[1].split("</N>")[0]);
			const g = bigintConversion.base64ToBigint(string.split("<G>")[1].split("</G>")[0]);
			const publicKey: paillierBigint.PublicKey = new paillierBigint.PublicKey(n,g)
			const pEnc = new paillierBigint.PublicKey(n,g);
			const privateKey: paillierBigint.PrivateKey = new paillierBigint.PrivateKey(lambda, mu, publicKey);
			const msg = new Uint8Array(bigintConversion.textToBuf("test message to encrypt"));
			const encMsg = pEnc.encrypt(bigintConversion.bufToBigint(msg));
			// const encMsg_byte = new Uint8Array(bigintConversion.bigintToBuf(encMsg));
			const msg2InputBytes = bigintConversion.bufToBigint(bigintConversion.textToBuf("some other"));
			const msg2 = pEnc.plaintextAddition(encMsg, msg2InputBytes);
			const decMsg = privateKey.decrypt(encMsg);
			const decMsg2 = privateKey.decrypt(msg2);

			const sign = new SigningClient();
			const signed = await sign.signMessage(smInput);

			const ls:MpcWallet.Model.SignatureRecid[] = get(localSigs);
			ls.push(signed);

			return signed;

		} else {
			throw new Error(`Key not found: ${key}`);
		}
	}

	storeKeys = async (keys:MpcWallet.Model.PartyKeyPair[], p: MpcWallet.Model.GenerateKeyParams, compress:boolean, encode:boolean) => {
		for (let key of keys) {
			const name = `partyKeys-${key.PartyNum}-${p.uuid}`;
			let value = JSON.stringify(key, replacer);
			if (compress) {

				value = await this.compressKey_LZMA(value);
			}
			// const test = await this.compressKey(value);
			storage.set(name, value);
		}
	}

	grabKeys = (partyNum:number, keyID: string, parse=true) => {
		const key = `partyKeys-${partyNum}-${keyID}`;
		const storedKey:string|null = storage.get(key);
		let partyKey:MpcWallet.Model.PartyKeyPair | string = "";
		if (storedKey) {
			partyKey = parse ? JSON.parse(storedKey) as MpcWallet.Model.PartyKeyPair : storedKey as string;
			return partyKey;
		} else {
			throw new Error(`Key not found: ${key}`);
		}
	}

	testCompressKey = async () => {
		const key = this.grabKeys(1, "c4b08bf3-d9b7-49ed-ab97-2f9c7e894d2e", false);
		const compressLZMA = await this.compressKey_LZMA(key as string);
		// console.log('%csrc\lib\services\mpcWallet\services.ts:239 compressLZMA', 'color: #007acc;', compressLZMA);
		// const compressLZMABase64 = bigintConversion.bigintToBase64(bigintConversion.bufToBigint(compressLZMA));
		// localStorage.setItem("compressLZMA", compressLZMABase64);
		// const compressKeyLZString = this.compressKey_LZString(key as string);
		// console.log(`🗝️ Compressed Key LZMA`, compressLZMA);
		// console.log(`🗝️ Compressed Key LZString`, compressKeyLZString);
		// console.log(`🗝️ NonCompressed Key`, key);
		// // const uncompressKey = await this.uncompressKey(compress);
		// // console.log(`🗝️ uncompressKey`, uncompressKey);
	
		return compressLZMA;
	}

	testDecompressKey  = async (compressedKey:string) => {
		const base64ToUint = bigintToUint8Array(bigintConversion.base64ToBigint(compressedKey));
		console.log('%csrc\lib\services\mpcWallet\services.ts:261 base64ToUint', 'color: #007acc;', base64ToUint);
		const decompressedLZMA = await this.decompressKey_LZMA(base64ToUint);
		console.log(`🗝️ decompressedLZMA`, decompressedLZMA);
		// localStorage.setItem("compressLZMA", compressLZMABase64);
		// const compressKeyLZString = this.compressKey_LZString(key as string);
		// console.log(`🗝️ Compressed Key LZMA`, compressLZMA);
		// console.log(`🗝️ Compressed Key LZString`, compressKeyLZString);
		// console.log(`🗝️ NonCompressed Key`, key);
		// // const uncompressKey = await this.uncompressKey(compress);
		// // console.log(`🗝️ uncompressKey`, uncompressKey);
	
		return decompressedLZMA;
	}

	compressKey_LZMA = async (key:string): Promise<string> => {
		return new Promise((resolve, reject) => {
			lzma.LZMA_WORKER.compress(key, 1, (result, error) => {
				if (error) {
					reject(error);
				} else {
					resolve( bigintConversion.bigintToBase64(bigintConversion.bufToBigint(new Uint8Array(result))));
				}
			});
		});
	}
	decompressKey_LZMA = async (key:Uint8Array|string): Promise<string> => {
		if (typeof key === "string") {
			key = base64ToUint8Array(key)
		}
		return new Promise((resolve, reject) => {
			lzma.LZMA_WORKER.decompress(key, (result, error) => {
				if (error) {
					reject(error);
				} else {
					resolve(result);
				}
			});
		});
	}

	compressKey_LZString = (key:string) => {
		const compressedString = LZString.compressToUint8Array(key);
		// return toHexString(compressedString);
	}

	uncompressKey = (key:Uint8Array) => {
		const decompressedString = LZString.decompressFromUint8Array(key);
		return decompressedString;
	}

	encryptKeyLocal = async (message:string) => {
		if (!message) {
			throw new Error("Key is required");
		}
		const _accountInformation = get(accountInformation);
		const encoded = await AES.encryptKey(message, String(_accountInformation.cid))
		console.log('%csrc\lib\services\mpcWallet\services.ts:314 encoded', 'color: #007acc;', encoded);
		const encodedString = arrayBufferToBase64(encoded);
		return encodedString;
	}

	decryptKeyLocal = async (message:string) => {
		if (!message) {
			throw new Error("Key is required");
		}
		const _accountInformation = get(accountInformation);
		const decoded = await AES.decryptKey(message, String(_accountInformation.cid))
		console.log('%csrc\lib\services\mpcWallet\services.ts:314 decoded', 'color: #007acc;', decoded);
		return decoded;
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