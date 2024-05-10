import Storage from '../utilities/storage';
import { writable, get } from 'svelte/store';
import { KeygenClient } from './services/keygenClient';
import { sleep } from '../utilities/general';
import * as bigintConversion from 'bigint-conversion';
import BN from 'bn.js';

export const sharesList: Writable<any[]> = writable([]);
export const keysList: Writable<MpcWallet.Model.PartyKeyPair[]> = writable([]);

const storage = new Storage();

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

	test3_GenKeys = async () => {
		// this.serviceFactory.registerSingletonService('IBroadcastTransport', () => new LocalBroadcastTransport());
		// this.serviceFactory.registerSingletonService('ISignupService', () => new LocalSignupService());
		const p: MpcWallet.Model.GenerateKeyParams = {
			shareCount: 3,
			threshold: 1,
			uuid: crypto.randomUUID() //'08095a6d-17ae-45ab-842e-cb274592d716' //crypto.randomUUID() // HARDCODED FOR TESTING TODO: REMOVE
		};

		const tasks: any[] = [];
		sharesList.set([]);

		for (let i = 0; i < p.shareCount; i++) {
			// tasks.push(await this.createKeyGenClientWorker(p));
			setTimeout(() => {
				tasks.push(this.createKeyGenClientWorker(p, i));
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
		const p: MpcWallet.Model.GenerateKeyParams = {
			shareCount: 3,
			threshold: 1,
			uuid: crypto.randomUUID()
		};
		const partyNums = [1, 3];

		for (let i = 0; i <= p.threshold; i++) {
			const k = partyNums[i];
			setTimeout(() => {
				const message = bigintConversion.textToBuf("12345678901234567890123456789012");
				this.signMessageWorker(p.uuid, k, "395460ec-981f-4f0c-aca9-d3787012be8c", new Uint8Array(message) );
			}, 1 + i * 1000);
		}

	}

	createKeyGenClientWorker = async (p: MpcWallet.Model.GenerateKeyParams, i) => {
		const kgs = new KeygenClient();
		const partyKeys = await kgs.generateKeypairs(p);

		// console.log('Key generation and storage complete for party:', partyKeys.PartyNum);
		console.log(`🗝️ Party Key ${i+1}`, partyKeys);

		const k:MpcWallet.Model.PartyKeyPair[] = get(keysList);
		k.push(partyKeys);

		return partyKeys;
	};

	signMessageWorker = async (uuid:string, partyNum:number, keyID: string, message:Uint8Array) => {
		const key = `partyKeys-${partyNum}-${keyID}`;
		const storedKey = storage.get(key);
		if (storedKey) {
			const partyKeys = JSON.parse(storedKey);
			const smInput = {
				Uuid: uuid,
				Message: message,
				PartyKeyPair: partyKeys
			} 
		}
		debugger
	}

	storeKeys = async (keys:MpcWallet.Model.PartyKeyPair[], p: MpcWallet.Model.GenerateKeyParams) => {
		for (let key of keys) {
			const name = `partyKeys-${key.PartyNum}-${p.uuid}`;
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