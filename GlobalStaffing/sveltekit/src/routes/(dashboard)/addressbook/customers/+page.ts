import type { PageLoad } from './$types';
import { Customers } from '$lib/components/AddressBook/services';

const customers = new Customers();

export const load = (async ({ url, parent }) => {
	await parent();
	return {
		title: 'Customers',
		action: [{ text: 'New Customer', callback: () => customers.newCustomer() }]
	} satisfies Route.Data;
}) satisfies PageLoad;
