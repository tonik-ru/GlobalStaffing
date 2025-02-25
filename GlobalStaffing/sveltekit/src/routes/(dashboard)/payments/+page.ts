import type { PageLoad } from './$types';
import { redirect } from '@sveltejs/kit';
import { RecurringModals } from '$lib/components/modals/recurringModals';

export const load = (async ({parent}) => {
	const parentData = await parent();
    const title = 'payments';
    if (!parentData.permissions.payment) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({open: true, type: 'error', message: `You do not have permission to access ${title ?? 'this'}.`, timeout: 2500});
		throw redirect(302, '/');
	}
    return {
        wide:true,
        title:'Payments',
        contentPadding:0,
        allowScroll:true

    };
}) satisfies PageLoad;