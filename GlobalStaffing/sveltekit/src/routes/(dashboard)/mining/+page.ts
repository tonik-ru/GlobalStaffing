import type { PageLoad } from './$types';
import { Invoices } from '$lib/components/Invoices/services';
import { eActiveStatus } from '$lib/services/misc/types';
import { redirect } from '@sveltejs/kit';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { get } from 'svelte/store';
import { accountInformation } from '$lib/services/utilities/stores';
import { Navigation } from '$components/Header/services';
import { device } from '$services/utilities/general';

export const load = (async ({ url, parent }) => {
	const parentData = await parent();
	const navigation = new Navigation();
	const _device = get(device);
	if (!navigation.miningMenus.visibility) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({ open: true, type: 'error', message: `You do not have permission to access the mining page. Please contact support.`, timeout: 2500 });
		throw redirect(302, '/');
	} else if (url.pathname.toLowerCase() === '/mining' && _device.desktop) {
		throw redirect(302, '/mining/dashboard');
	}
	return {
		wide: false,
		title: 'Mining',
		autoScale: true
	} satisfies Route.Data;
}) satisfies PageLoad;
