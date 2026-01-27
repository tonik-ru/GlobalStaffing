import { eActiveStatus } from '$lib/services/misc/types';
import type { LayoutLoad } from './$types';
import { redirect } from '@sveltejs/kit';
import { goto } from '$app/navigation';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { device } from '$lib/services/utilities/general';
import { get } from 'svelte/store';
import { eInvestmentsType, InvestmentsServices } from '$lib/components/Earn/services';
import { gotoAdvanced } from '$services/utilities/urls';
import { accountInformation } from '$lib/services/utilities/stores';
// import { PaymentsInterface } from '$lib/components/Payments3/services';

export const load = (async ({ parent, url }) => {
	const parentData = await parent();
	const _accountInformation = get(accountInformation);
	const title = 'Staking';
	const investmentsServices = new InvestmentsServices();
	if (!parentData.permissions.payment) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({ open: true, type: 'error', message: `You do not have permission to access ${title ?? 'this'}.`, timeout: 2500 });
		throw redirect(302, '/');
	} else if (_accountInformation.systemState !== eActiveStatus.Active) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({ open: true, type: 'error', message: `Your account is not active. Please contact support.`, timeout: 2500 });
		throw redirect(302, '/');
	}
	const _device = get(device);
	return {
		// wide: true,
		title: 'Staking',
		titleDesktop: false,
		background: false,
		contentPadding: 6,
		contentPaddingMobile: 0,
		allowScroll: true,
		allowScrollMobile: false,
		customPull: _device.desktop ? false : true,
		// allowScroll: false,
		action: [
			{
				text: 'Create Position',
				callback: () => gotoAdvanced('/earn/new', { type: eInvestmentsType.LP })
			}
		]
	} satisfies Route.Data;
}) satisfies LayoutLoad;
