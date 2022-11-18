import { get, writable } from 'svelte/store';
import Fetch from '../../services/utilities/fetch';

const DepositMethods = {
	states: {},
	data: {
		exchanges: undefined,
	},
};

export const DepositInterface = writable(DepositMethods);

export const getBankAccount = async () => {
	const _DepositInterface = get(DepositInterface);
	const response = await Fetch.POSTJSON('getBankAccount');
	if (response.ok) {
	}
};
