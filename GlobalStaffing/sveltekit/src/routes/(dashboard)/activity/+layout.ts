import { redirect } from '@sveltejs/kit';
import type { LayoutLoad } from './$types';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import _ from '$lib/services/utilities/languages';
import { get } from 'svelte/store';
import { accountInformation } from '$lib/services/utilities/stores';

export const load = (async ({ parent }) => {
	const title = 'Activity';
	const parentData = await parent();
	const _accountInformation = get(accountInformation);
	if (!parentData.permissions.activity) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({ open: true, type: 'error', message: `You do not have permission to access ${title ?? 'this'} page.`, timeout: 2500 });
		throw redirect(302, '/');
	}

	return {
		wide: true,
		title: title
		// tabs: [
		// 	{
		// 		name: 'Debit',
		// 		route: '/activity',
		// 		routeName: 'activity',
		// 		title: _.GetLabel('Credit/Debits')
		// 	},
		// 	{ name: 'Schedule', route: '/activity/scheduled', routeName: 'scheduled', title: _.GetLabel('Scheduled') },

		// 	{ name: 'Quickbooks', route: '/activity/quickbooks', routeName: 'quickbooks', title: _.GetLabel('Quickbooks'), visibility: _accountInformation.accountingToken }
		// ]
	} satisfies Route.Data;
}) satisfies LayoutLoad;
