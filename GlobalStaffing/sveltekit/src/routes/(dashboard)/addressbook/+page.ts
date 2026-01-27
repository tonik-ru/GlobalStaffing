import type { PageLoad } from './$types';
import { AddressBook } from '$lib/components/AddressBook/services';
const addressBook = new AddressBook();

export const load = (async ({ url, parent }) => {
	await parent();
	return {
		title: 'Address Book',
		wide: false,
		autoScale: true,
		action: [{ text: 'New Recipient', callback: () => addressBook.newRecipient() }]
	} satisfies Route.Data;
}) satisfies PageLoad;
