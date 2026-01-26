import { eAppType, eExchange, eExchangeTypes, eStatus } from "$services/misc/types";
import { storeUpdate } from "$services/utilities/stores";
import { writable, get } from "svelte/store";
import { getApps, saveApp } from "$lib/components/Accounts/services";
import fetch from "$services/utilities/fetch";
import { RecurringModals } from "$lib/components/modals/recurringModals";

const recurringModals = new RecurringModals();

export class IntegrationsState {
	apps: AddressBook.app[] = [];
	selectedApp: Partial<AddressBook.app> = {};
}
export const IntegrationsStore = writable<IntegrationsState>(new IntegrationsState());

export class IntegrationsUIState {
	loading = false;
	modalOpen = false;
	isNew = true;
}
export const IntegrationsUIStore = writable<IntegrationsUIState>(new IntegrationsUIState());

export class IntegrationsData {
	exchangeOptions = [
		{ text: 'Binance', value: eExchangeTypes.Binance },
		{ text: 'Coinbase', value: eExchangeTypes.Coinbase },
		{ text: 'OKX', value: eExchangeTypes.OKX },
		{ text: 'Gate.io', value: eExchangeTypes.GateIo },
		{ text: 'MEXC', value: eExchangeTypes.Mexc },
		{ text: 'Kraken', value: eExchangeTypes.Kraken }
	];
}

export class IntegrationsServices {
	async init() {
		await storeUpdate(IntegrationsUIStore, { loading: true });
		const allApps = await getApps(true);
		const exchangeApps = allApps.filter((app) => app.type === eAppType.Exchange);
		await storeUpdate(IntegrationsStore, { apps: exchangeApps });
		await storeUpdate(IntegrationsUIStore, { loading: false });
	}

	openAdd() {
		const newApp: Partial<AddressBook.app> = {
			id: -1,
			name: '',
			type: eAppType.Exchange,
			exchangeID: eExchange.Binance,
			apiKey: '',
			secretKey: '',
			status: eStatus.NewAdded
		};
		storeUpdate(IntegrationsStore, { selectedApp: newApp });
		storeUpdate(IntegrationsUIStore, { modalOpen: true, isNew: true });
	}

	openEdit(app: AddressBook.app) {
		const editApp: Partial<AddressBook.app> = {
			...app,
			secretKey: '',
			status: eStatus.Updated
		};
		storeUpdate(IntegrationsStore, { selectedApp: editApp });
		storeUpdate(IntegrationsUIStore, { modalOpen: true, isNew: false });
	}

	async save() {
		const state = get(IntegrationsStore);
		const uiState = get(IntegrationsUIStore);
		const app = state.selectedApp as AddressBook.app;

		if (!app.name || !app.apiKey) {
			return;
		}

		await storeUpdate(IntegrationsUIStore, { loading: true });

		const response = await fetch.POSTJSON('saveApp', { data: app });
		if (response.ok) {
			const result = await response.json();
			if (result.errors && result.errors.length) {
				await storeUpdate(IntegrationsUIStore, { loading: false });
				return;
			}
			await recurringModals.hellobar_success({
				open: true,
				type: 'success',
				title: uiState.isNew ? 'Integration Created Successfully' : 'Integration Updated Successfully'
			});
			await this.closeModal();
			await this.init();
		} else {
			await storeUpdate(IntegrationsUIStore, { loading: false });
		}
	}

	async closeModal() {
		await storeUpdate(IntegrationsUIStore, new IntegrationsUIState(), { replace: true });
		await storeUpdate(IntegrationsStore, new IntegrationsState(), { replace: true });
	}

	delete(app: AddressBook.app) {
		recurringModals.confirmAction({
			title: 'Delete Integration',
			text: `Are you sure you want to delete "${app.name}"?`,
			OnSubmitRun: async () => {
				await storeUpdate(IntegrationsUIStore, { loading: true });
				const deleteData = { ...app, status: eStatus.Deleted };
				const response = await fetch.POSTJSON('SaveApp', { data: deleteData });
				if (response.ok) {
					await recurringModals.hellobar_success({
						open: true,
						type: 'success',
						title: 'Integration Deleted Successfully'
					});
					await this.init();
				}
				await storeUpdate(IntegrationsUIStore, { loading: false });
			}
		});
	}
}

