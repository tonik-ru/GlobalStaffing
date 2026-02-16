import { eStatus } from '$lib/services/misc/types';
import { get, writable } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';
import { storeUpdate } from '$services/utilities/stores';
import { RecurringModals } from '$lib/components/modals/recurringModals';

export class CustomerAccountsServices {
	recurringModals = new RecurringModals();
	loadCustomerAccounts = async (clearCache = false) => {
		const _CustomerAccountsStore = get(CustomerAccountsStore);
		const input: Customers.GetCustomersInput = {
			name: _CustomerAccountsStore.filters.name,
			tag: _CustomerAccountsStore.filters.tag
		};
		const response = await fetch.POSTJSON('getcustomers', input, { cache: true, cacheMaxAgeSeconds: 60, forceNewCache: clearCache });
		if (response.ok) {
			const data: Customers.GetCustomersResult = await response.json();
			await storeUpdate(CustomerAccountsStore, { customers: data.customers }, { replace: false });
			return data;
		}
		return null;
	};

	openCustomer = async (customer: Customers.CustomerViewCompliance) => {
		const _CustomerAccountsStore = get(CustomerAccountsStore);
		_CustomerAccountsStore.openCustomer = true;
		_CustomerAccountsStore.customer = structuredClone(customer);
		await storeUpdate(CustomerAccountsStore, _CustomerAccountsStore, { replace: false });
	};

	saveCustomers = async () => {
		const _CustomerAccountsStore = get(CustomerAccountsStore);
		if (!_CustomerAccountsStore.customer) return false;
		_CustomerAccountsStore.customer.status = eStatus.Updated;
		const response = await fetch.POSTJSON('SaveCustomers', { customer: _CustomerAccountsStore.customer });
		if (response.ok) {
			this.recurringModals.hellobar_success({ open: true, type: 'success', title: 'Customer Saved Successfully' });
			await this.loadCustomerAccounts(true);
			await this.clearCustomerDetails();
			return true;
		}
		return false;
	};

	clearCustomerDetails = async () => {
		const _CustomerAccountsStore = get(CustomerAccountsStore);
		_CustomerAccountsStore.openCustomer = false;
		_CustomerAccountsStore.customer = undefined;
		await storeUpdate(CustomerAccountsStore, _CustomerAccountsStore, { replace: false });
	};
}

export class CustomerAccountsState {
	filters: Customers.GetCustomersInput = {
		name: '',
		tag: ''
	};
	customers: Customers.CustomerViewCompliance[] = [];

	openCustomer: boolean = false;
	customer: Customers.CustomerViewCompliance | undefined;
}

export class CustomerAccountsData {
	customersGridHeaders: iDataGridDynamicHeader[] = [
		{ text: 'ID', id: 'id' },
		{ text: 'Name', id: 'name' },
		{ text: 'Tag', id: 'tag' },
		{ text: 'Tier', id: 'tierID' },
		{ text: 'System Gas', id: 'allowGasReplenish', dataType: 'boolean-graphic' }, //allowed keys -> checkmarks
		{ text: 'Hot Wallet', id: 'allowHotWallet', dataType: 'boolean-graphic' }, //allowed keys -> checkmarks
		{ text: 'Reserve', id: 'allowReserve', dataType: 'boolean-graphic' }, //allowed keys -> checkmarks
		{ text: 'System Exchange', id: 'allowSystemExchange', dataType: 'boolean-graphic' }, //allowed keys -> checkmarks
		{ text: 'Exchange Fee', id: 'feeExchangeSpread', dataType: 'percentage' }, //percentage
		{ text: 'Min Fee Balance', id: 'feeReplenishMin', dataType: 'currency' },
		{ text: 'Status', id: 'activeStatus', customCellID: 'activeStatus' },
		{ text: 'Theme', id: 'themeName' },
		{ text: 'Master User', id: 'masterUsername' },
		{ text: 'Registered', id: 'startDate', dataType: 'date' }
	];
}

export const CustomerAccountsStore = writable(new CustomerAccountsState());
