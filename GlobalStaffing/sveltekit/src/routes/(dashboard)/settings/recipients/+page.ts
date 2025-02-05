import type { PageLoad } from './$types';
import { AddressBook } from '$lib/components/AddressBook/services';

const addressBook = new AddressBook();

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'Recipients',
		wide: false,
		autoScale:true,
		mobileView: 'modal',
		action: [{ text: 'New', callback: () => addressBook.newRecipient() }]
	};
}) satisfies PageLoad;
