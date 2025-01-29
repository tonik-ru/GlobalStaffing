import { redirect } from '@sveltejs/kit';
import type { LayoutLoad } from './$types';
import { RecurringModals } from '$lib/components/modals/recurringModals';

export const load = (async ({parent}) => {
	const title = 'Activity';

	const parentData = await parent();
	if (!parentData.permissions.activity) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({open: true, type: 'error', message: `You do not have permission to access ${title ?? 'this'} page.`, timeout: 2500});
		throw redirect(302, '/');
	}

	return {
		wide: true,
		title: title,
	};
}) satisfies LayoutLoad;
