import type { PageLoad } from './$types';
import { Invoices } from '$lib/components/Invoices/services';
import { eActiveStatus } from '$lib/services/misc/types';
import { redirect } from '@sveltejs/kit';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { get } from 'svelte/store';
import { accountInformation } from '$lib/services/utilities/stores';
import { goto } from '$app/navigation';

export const load = (async ({ url, parent }) => {
	const parentData = await parent();
	const _accountInformation = get(accountInformation);
	if (_accountInformation.systemState !== eActiveStatus.Active) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({ open: true, type: 'error', message: `Your account is not active. Please contact support.`, timeout: 2500 });
		throw redirect(302, '/');
	}
	const invoices = new Invoices();
	return {
		wide: false,
		title: 'Invoices',
		autoScale: true,
		action: [
			{
				text: 'New Invoice',
				callback: () => {
					// invoices.loadInvoice();
					goto('/invoices/new');
				}
			}
		]
	} satisfies Route.Data;
}) satisfies PageLoad;

//<Button text="New Request" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => invoices.loadInvoice()} />
