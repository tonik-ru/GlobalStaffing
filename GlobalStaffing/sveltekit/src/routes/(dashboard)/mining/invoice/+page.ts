import type { PageLoad } from './$types';
import { goto } from '$app/navigation';
import { get } from 'svelte/store';
import { permissions } from '$services/utilities/permissions';
import { redirect } from '@sveltejs/kit';
import { RecurringModals } from '$components/modals/recurringModals';

export const load = (async ({ parent }) => {
	const parentData = await parent();
	const _permissions = get(permissions);
	if (!_permissions.backoffice_mining || (!_permissions.invoices && !_permissions.payment)) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({ open: true, type: 'error', message: `You do not have permission to access the invoice page. Please contact support.`, timeout: 2500 });
		throw redirect(302, '/');
	}

	return {
		wide: true,
		title: 'Invoice Generator',
		titleDesktop: false,
		contentPadding: 0,
		background: false,
		action: [
			{
				text: 'Cancel',
				kind: 'default ',
				callback: () => goto('/earn')
			}
		]
	} satisfies Route.Data;
}) satisfies PageLoad;
