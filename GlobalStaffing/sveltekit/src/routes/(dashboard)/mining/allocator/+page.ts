import type { PageLoad } from './$types';
import { goto } from '$app/navigation';
import { get } from 'svelte/store';
import { permissions } from '$services/utilities/permissions';
import { redirect } from '@sveltejs/kit';
import { RecurringModals } from '$components/modals/recurringModals';

export const load = (async ({ parent }) => {
	const parentData = await parent();
	const _permissions = get(permissions);
	if (!_permissions.payment) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({ open: true, type: 'error', message: `You do not have permission to access the prepayment page. Please contact support.`, timeout: 2500 });
		throw redirect(302, '/');
	}
	return {
		wide: true,
		title: 'Prepayment',
		titleDesktop: false,
		contentPadding: 0,
		background: false
	};
}) satisfies PageLoad;
