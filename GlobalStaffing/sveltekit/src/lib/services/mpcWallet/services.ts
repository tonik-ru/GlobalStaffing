import { KeygenClient } from './services/keygenClient';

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

		for (let i = 0; i < p.shareCount; i++) {
			// tasks.push(await this.createKeyGenClientWorker(p));
			tasks.push(this.createKeyGenClientWorker(p));
		}

		Promise.all(tasks).then((task) => {
			console.log('All key generation tasks completed.', task);
		});
	};

	createKeyGenClientWorker = async (p: MpcWallet.Model.GenerateKeyParams) => {
		const kgs = new KeygenClient();
		const partyKeys = await kgs.generateKeypairs(p);

		// Simulating storage retrieval and save using localStorage
		// let storage = localStorage.getItem("partyKeys");
		// let partyKeysData = storage ? JSON.parse(storage) : [];

		// partyKeysData.push({
		//   id: `partyKeys-${partyKeys.partyNum}-${p.uuid}`,
		//   value: objectConverterStringify(partyKeys),
		// });

		// localStorage.setItem("partyKeys", JSON.stringify(partyKeysData));

		console.log('Key generation and storage complete for party:', partyKeys.partyNum);

		return partyKeys;
	};
}
