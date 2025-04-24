import type { LayoutLoad } from './$types';
import { redirect } from '@sveltejs/kit';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';
import { RecurringModals } from '$lib/components/modals/recurringModals';

const $permissions = get(permissions);
//ermissions?.settingsData?.customer?.allowGasReplenish
export const load = (async ({ parent }) => {
	const title = 'Fees Center';
	const parentData = await parent();
	// if (!$permissions.settingsData.customer.allowGasReplenish) {
	// 	const recurringModals = new RecurringModals();
	// 	recurringModals.hellobar_error({open: true, type: 'error', message: `You do not have permission to access ${title ?? 'this'} page.`, timeout: 2500});
	// 	throw redirect(302, '/');
	// }
	return {
		mobileView: 'modal',
		title: title,
		autoScale: true,
		wide: false,
		tabs: [
			{ route: '/settings/gas', routeName: 'gas', title: 'Spend' },
			{ route: '/settings/gas/details', routeName: 'details', title: 'Details' }
		] as UI.tabs[]
	};
}) satisfies LayoutLoad;
