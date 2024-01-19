import type { PageLoad } from './$types';
import { Customers } from '$lib/components/AddressBook/services';

const customers = new Customers();

export const load = (async () => {
	return {
		title: 'Customers',
		mobileView: 'modal',
		action: {
			text: 'New',
			callback: () => customers.newCustomer()
		} as UI.Layout.Action
	};
}) satisfies PageLoad;
