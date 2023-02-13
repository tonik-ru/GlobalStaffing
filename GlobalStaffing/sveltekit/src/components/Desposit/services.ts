import { get, writable } from 'svelte/store';
import Fetch from '../../services/utilities/fetch';

const DepositMethods: any = {
	states: {},
	data: {
		exchanges: undefined,
		selectedAccount: null,
	},
	modal: {
		openExchange: false,
	},
};

export const DepositInterface = writable(DepositMethods);

export const getBankAccount = async () => {
	const _DepositInterface = get(DepositInterface);
	console.log(_DepositInterface.data.selectedAccount);
	// const response = await Fetch.POSTJSON('getBankAccount');
	// if (response.ok) {
	// }
};
