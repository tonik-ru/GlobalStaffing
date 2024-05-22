import Storage from '../utilities/storage';
import { writable, get } from 'svelte/store';
import { KeygenClient } from './services/keygenClient';
import { sleep } from '../utilities/general';
import * as bigintConversion from 'bigint-conversion';
import BN from 'bn.js';
// import Worker from "$lib/services/mpcWallet/keygenWorker?worker";
import * as paillierBigint from 'paillier-bigint';
import { BigInteger } from './services/bigInt';
import { SigningClient } from './services/signingClient';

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

	async test3_GenKeys_workers() {
        const p: MpcWallet.Model.GenerateKeyParams = {
            shareCount: 3,
            threshold: 1,
            uuid: crypto.randomUUID()
        };

        keysList.set([]);

        // const worker = new Worker('../src/lib/services/mpcWallet/keygenWorker.js');
		// const worker = new Worker();

debugger
        // worker.onmessage = (event) => {
        //     const { result, index } = event.data;
        //     console.log(`Received from worker ${index}:`, result);

        //     let k: MpcWallet.Model.PartyKeyPair[] = get(keysList);
        //     k.push(result);  // Assuming result is the key pair
        //     keysList.set(k);  // Update Svelte store
        // };

        // worker.onerror = (error) => {
        //     console.error('Worker error:', error);
        // };

        // for (let i = 0; i < p.shareCount; i++) {
        //     worker.postMessage({ p, index: i});
        //     await sleep(100); // To stagger the requests slightly
        // }

        let k: MpcWallet.Model.PartyKeyPair[] = get(keysList);
        while (k.length < p.shareCount) {
            await sleep(1000);
            k = get(keysList);
        }

        // Assume storeKeys is defined elsewhere
        this.storeKeys(k, p);
        // worker.terminate();  // Clean up the worker

        return k;
    }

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

		this.storeKeys(k, p);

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
				this.signMessageWorker(p.uuid, k, "78685887-100f-48a7-a3ec-19bf786ce7ca", new Uint8Array(message) );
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
		const storedKey = storage.get(key);
		if (storedKey) {
			let partyKey:MpcWallet.Model.PartyKeyPair = JSON.parse(storedKey);
			const smInput:MpcWallet.Model.SignMessageInput = {
				uuid: uuid,
				message: message,
				partyKeyPair: partyKey
			}
			
			if (typeof partyKey === "string") {
				partyKey = JSON.parse(partyKey);
			}

			const string = partyKey.PartyKeys.dk;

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

	storeKeys = async (keys:MpcWallet.Model.PartyKeyPair[], p: MpcWallet.Model.GenerateKeyParams) => {
		for (let key of keys) {
			const name = `partyKeys-${key.PartyNum}-${p.uuid}`;
			debugger
			const value = JSON.stringify(key, replacer);
		
			storage.set(name, value);
		}
	}
}

function replacer(key, value) {
	if (typeof value === 'bigint') {
		return bigintConversion.bigintToHex(value);
	} else {
		return value;
	}
}