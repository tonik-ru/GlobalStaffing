import type { PageLoad } from './$types';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';
import { RecurringModals } from '$lib/components/modals/recurringModals';

const _RecurringModals = new RecurringModals();

const uploadCSVOpen = () => {
	const _permissions = get(permissions);
	if (_permissions.NFTEdit) {
		let filebox = document.getElementById('w_csvFilelbl');
		if (filebox) {
			filebox.click();
		}
	} else {
		_RecurringModals.noPermissions();
	}
};

export const load = (async () => {
	return {
		title: 'Workers v2',
		action: { text: 'Upload CSV', callback: uploadCSVOpen } as UI.Layout.Action,
		contentPadding: 0
	};
}) satisfies PageLoad;
