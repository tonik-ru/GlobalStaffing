import { get, writable } from 'svelte/store';
import Fetch from '$lib/services/utilities/fetch';

const DepositMethods = {
	states: {},
	data: {
		exchanges: undefined,
		selectedAccount: {} as iAccountView3
	},
	modal: {
		openExchange: false
	}
};

export const DepositInterface = writable(DepositMethods);

export const getBankAccount = async () => {
	const _DepositInterface = get(DepositInterface);
	console.log(_DepositInterface.data.selectedAccount);
	// const response = await Fetch.POSTJSON('getBankAccount');
	// if (response.ok) {
	// }
};
