import type { LayoutLoad } from './$types';
import { redirect } from '@sveltejs/kit';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { PaymentsInterface } from '$lib/components/Payments2/services';
import { storeUpdate } from '$services/utilities/stores';
import { get } from 'svelte/store';

export const load = (async ({parent, url}) => {
	const parentData = await parent();
    const title = 'payments';
    if (!parentData.permissions.payment) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({open: true, type: 'error', message: `You do not have permission to access ${title ?? 'this'}.`, timeout: 2500});
		throw redirect(302, '/');
	}

    const $payments = get(PaymentsInterface);
    const valid = await $payments.navigateValidate(url.pathname);
    if (!valid) {
        throw redirect(302, '/payments');
    }
    // console.log(url.pathname);

    return {
        wide:true,
        title:'Payments',
        contentPadding:0,
        allowScroll:true

    };
}) satisfies LayoutLoad;