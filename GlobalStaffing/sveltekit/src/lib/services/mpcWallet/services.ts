import { writable } from 'svelte/store';
import { KeygenClient } from './services/keygenClient';

export const sharesList: Writable<any[]> = writable([]);
export const vssList: Writable<any[]> = writable([]);
export const dProofList: Writable<any[]> = writable([]);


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
		vssList.set([]);
		dProofList.set([]);

		for (let i = 0; i < p.shareCount; i++) {
			// tasks.push(await this.createKeyGenClientWorker(p));
			setTimeout(() => {
				tasks.push(this.createKeyGenClientWorker(p, i));
			}, 1 + i * 1000);
		}

		// Promise.all(tasks).then((task) => {
		// 	console.log('All key generation tasks completed.', task);
		// });
	};

	createKeyGenClientWorker = async (p: MpcWallet.Model.GenerateKeyParams, i) => {
		const kgs = new KeygenClient();
		const partyKeys = await kgs.generateKeypairs(p);

		// console.log('Key generation and storage complete for party:', partyKeys.PartyNum);
		console.log(`🗝️ Party Key ${i+1}`, partyKeys);

		return partyKeys;
	};
}
