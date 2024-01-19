import type { PageLoad } from './$types';
import { AddressBook } from '$lib/components/AddressBook/services';

const addressBook = new AddressBook();

export const load = (async () => {
	return {
		title: 'Recipients',
		mobileView: 'modal',
		action: {
			text: 'New',
			callback: () => addressBook.newRecipient()
		} as UI.Layout.Action
	};
}) satisfies PageLoad;
