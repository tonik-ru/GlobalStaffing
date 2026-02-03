import { eAppType, eExchange, eExchangeTypes, eStatus } from "$services/misc/types";
import { storeUpdate } from "$services/utilities/stores";
import { writable, get } from "svelte/store";
import { getApps, saveApp } from "$lib/components/Accounts/services";
import fetch from "$services/utilities/fetch";
import { RecurringModals } from "$lib/components/modals/recurringModals";
import { ErrorModalAdd } from "$lib/components/elements/services";

const recurringModals = new RecurringModals();

export class IntegrationsState {
	apps: AddressBook.app[] = [];
	selectedApp: Partial<AddressBook.app> = {};
	defaultExchangeAppID: number = 0;
	setAsDefault: boolean = false;
	integrateBankWithdrawal: boolean = false;
}
export const IntegrationsStore = writable<IntegrationsState>(new IntegrationsState());

export class IntegrationsUIState {
	loading = false;
	modalOpen = false;
	isNew = true;
	connectionTestResult: 'none' | 'success' | 'failed' = 'none';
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
	async init(forceNewCache = false) {
		await storeUpdate(IntegrationsUIStore, { loading: true });
		const [allApps, customerData] = await Promise.all([
			getApps(true),
			this.getCustomerData(forceNewCache)
		]);
		const exchangeApps = allApps.filter((app) => app.type === eAppType.Exchange);
		await storeUpdate(IntegrationsStore, { 
			apps: exchangeApps,
			defaultExchangeAppID: customerData?.exchangeProviderAppID ?? 0
		});
		await storeUpdate(IntegrationsUIStore, { loading: false });
	}

	async getCustomerData(forceNewCache = false) {
		const response = await fetch.POSTJSONSILENT('getSettingsData', {}, { cache: true, cacheMaxAgeSeconds: 60, forceNewCache });
		if (response.ok) {
			const result = await response.json();
			return result.customer;
		}
		return null;
	}

	openAdd() {
		const state = get(IntegrationsStore);
		const hasNoApps = state.apps.length === 0;
		const newApp: Partial<AddressBook.app> = {
			id: -1,
			name: '',
			type: eAppType.Exchange,
			exchangeID: eExchange.Binance,
			apiKey: '',
			secretKey: '',
			status: eStatus.NewAdded
		};
		storeUpdate(IntegrationsStore, { selectedApp: newApp, setAsDefault: hasNoApps, integrateBankWithdrawal: false });
		storeUpdate(IntegrationsUIStore, { modalOpen: true, isNew: true });
	}

	openEdit(app: AddressBook.app) {
		const state = get(IntegrationsStore);
		const isCurrentDefault = state.defaultExchangeAppID === app.id;
		const editApp: Partial<AddressBook.app> = {
			...app,
			secretKey: '',
			status: eStatus.Updated
		};
		storeUpdate(IntegrationsStore, { selectedApp: editApp, setAsDefault: isCurrentDefault, integrateBankWithdrawal: false });
		storeUpdate(IntegrationsUIStore, { modalOpen: true, isNew: false });
	}

	async save() {
		const state = get(IntegrationsStore);
		const uiState = get(IntegrationsUIStore);
		const app = state.selectedApp as AddressBook.app;
		const isNew = uiState.isNew;
		const setAsDefault = state.setAsDefault;

		if (!app.name || !app.apiKey) {
			return;
		}

		await storeUpdate(IntegrationsUIStore, { loading: true });

		const response = await fetch.POSTJSON('saveApp', { data: app }, {errorHandler: {customErrorHandler: true}});
		if (response.ok) {
			const result = await response.json();
			if (result.errors && result.errors.length) {
				ErrorModalAdd({
					id: 'integration-save-error',
					title: result.errors[0]?.Value ?? 'Error saving integration',
					message: result.errors[0]?.Value2 ?? '',
					details: JSON.stringify(result.errors),
					trace: 'Integrations services - save()',
					critical: false
				});
				await storeUpdate(IntegrationsUIStore, { loading: false });
				return;
			}

			const savedAppId = isNew ? result?.app?.id : app.id;
			if (setAsDefault && savedAppId) {
				await this.setDefaultExchange(savedAppId);
			} else if (!setAsDefault && state.defaultExchangeAppID === app.id) {
				await this.setDefaultExchange(0);
			}
			if (state.integrateBankWithdrawal && savedAppId) {
				await fetch.POSTJSON('getBankAccount', { appID: savedAppId });
			}

			await recurringModals.success({
				title: isNew ? 'Integration Created Successfully' : 'Integration Updated Successfully'
			});

			await this.closeModal();
			await this.init(true);

			if (isNew && result?.app?.id) {
				const ipTestPassed = await this.testConnectionByAppId(result.app.id);
				if (!ipTestPassed) {
					await recurringModals.hellobar_success({
						open: true,
						type: 'warning',
						title: 'IP not whitelisted',
						message: 'Please make sure the IP is whitelisted before using the integration.'
					});
				} else {
					await recurringModals.success({
						title: 'IP whitelist confirmed'
					});
				}
			}

			
		} else {
			const errorBody = await response.text().catch(() => '');
			ErrorModalAdd({
				id: 'integration-save-error',
				title: 'Error saving integration',
				message: 'Request failed. Please try again.',
				details: errorBody,
				trace: `Integrations services - save() - ${response.status}`,
				critical: false
			});
			await storeUpdate(IntegrationsUIStore, { loading: false });
		}
	}

	async setDefaultExchange(appId: number) {
		const customerData = await this.getCustomerData();
		if (!customerData) return;
		
		customerData.exchangeProviderAppID = appId;
		await fetch.POSTJSON('saveCustomer', { customer: customerData });
	}

	async closeModal() {
		await storeUpdate(IntegrationsUIStore, new IntegrationsUIState(), { replace: true });
		await storeUpdate(IntegrationsStore, { selectedApp: {}, setAsDefault: false, integrateBankWithdrawal: false });
	}

	delete(app: AddressBook.app) {
		const state = get(IntegrationsStore);
		const isDefault = state.defaultExchangeAppID === app.id;
		
		recurringModals.confirmAction({
			title: 'Delete Integration',
			text: `Are you sure you want to delete "${app.name}"?${isDefault ? ' This is your default exchange.' : ''}`,
			OnSubmitRun: async () => {
				await storeUpdate(IntegrationsUIStore, { loading: true });
				const deleteData = { ...app, status: eStatus.Deleted };
				const response = await fetch.POSTJSON('SaveApp', { data: deleteData });
				if (response.ok) {
					if (isDefault) {
						await this.setDefaultExchange(0);
					}
					await recurringModals.hellobar_success({
						open: true,
						type: 'success',
						title: 'Integration Deleted Successfully'
					});
					await this.init(true);
				}
				await storeUpdate(IntegrationsUIStore, { loading: false });
			}
		});
	}

	async testConnection(): Promise<boolean> {
		const state = get(IntegrationsStore);
		const app = state.selectedApp;
		if (!app.id || app.id < 0) return false;

		await storeUpdate(IntegrationsUIStore, { loading: true, connectionTestResult: 'none' });
		const result = await this.testConnectionByAppId(app.id);
		await storeUpdate(IntegrationsUIStore, { loading: false, connectionTestResult: result ? 'success' : 'failed' });
		return result;
	}

	async testConnectionByAppId(appId: number): Promise<boolean> {
		try {
			const response = await fetch.POSTJSON('checkExchangeWhitelistWallet', {
				appID: appId,
				coin: 'USDC'
			});
			return response.ok;
		} catch {
			return false;
		}
	}

	async testConnectionWithFeedback(appId: number): Promise<boolean> {
		const result = await this.testConnectionByAppId(appId);
		if (result) {
			await recurringModals.hellobar_success({
				open: true,
				type: 'success',
				title: 'IP whitelist confirmed'
			});
		} else {
			await recurringModals.hellobar_success({
				open: true,
				type: 'warning',
				title: 'IP not whitelisted',
				message: 'Please whitelist the IP before using this integration.'
			});
		}
		return result;
	}
}

