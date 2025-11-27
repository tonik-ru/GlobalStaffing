import { writable } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';

export class CustomerAccountsServices {
	loadCustomerAccounts = async () => {
		const response = await fetch.POSTJSON('getcustomers', {}, { cache: true, cacheMaxAgeSeconds: 60 });
		if (response.ok) {
			const data = await response.json();
			return data;
		}
		return null;
	};
}

export class CustomerAccountsState {}
export class CustomerAccountsData {
	customersGridHeaders: iDataGridDynamicHeader[] = [
		{ text: 'ID', id: 'id' },
		{ text: 'Name', id: 'name' },
		{ text: 'Tag', id: '' },
		{ text: 'Tier', id: '' },
		{ text: 'System Gas', id: '' }, //allowed keys -> checkmarks
		{ text: 'Hot Wallet', id: '' }, //allowed keys -> checkmarks
		{ text: 'Reserve', id: '' }, //allowed keys -> checkmarks
		{ text: 'Exchange Fee', id: '' }, //percentage
		{ text: 'Min Fee Balance', id: '' },
		{ text: 'Status', id: '' },
		{ text: 'Theme', id: '' },
		{ text: 'Master User', id: '' },
		{ text: 'Registered', id: '' }
	];
}

export const CustomerAccountsStore = writable(new CustomerAccountsState());
