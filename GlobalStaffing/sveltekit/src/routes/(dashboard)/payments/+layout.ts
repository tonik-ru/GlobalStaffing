import type { LayoutLoad } from './$types';
import { redirect } from '@sveltejs/kit';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { device } from '$lib/services/utilities/general';
import { get } from 'svelte/store';
// import { PaymentsInterface } from '$lib/components/Payments3/services';

export const load = (async ({parent, url}) => {
	const parentData = await parent();
    const title = 'payments';
    if (!parentData.permissions.payment) {
		const recurringModals = new RecurringModals();
		recurringModals.hellobar_error({open: true, type: 'error', message: `You do not have permission to access ${title ?? 'this'}.`, timeout: 2500});
		throw redirect(302, '/');
	}
    const _device = get(device);

    // const $payments = get(PaymentsInterface);
    // const valid = await $payments.validateStepSource(url.pathname);
    // if (!valid) {
    //     throw redirect(302, '/paymentssinglepage');
    // }

    return {
        wide:false,
        title: !_device.desktop ? 'Payments' : '',
		autoScale:false,
		contentPadding:4,
        contentPaddingMobile:0,
		background:false,
        allowScroll:_device.desktop ? true : false,
        customPull:!_device.desktop ? true : false,
    };
}) satisfies LayoutLoad;