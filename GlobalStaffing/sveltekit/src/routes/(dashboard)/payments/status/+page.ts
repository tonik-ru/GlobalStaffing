import type { PageLoad } from './$types';
import { PaymentsInterface } from '$lib/components/Payments3/services';
import { get } from 'svelte/store';
import { redirect } from '@sveltejs/kit';
export const load = (async () => {
    const paymentsInterface = get(PaymentsInterface);
    if (!paymentsInterface.transactionResults?.transactionID) {
        return redirect(302, '/payments');
    }
    return {  };
}) satisfies PageLoad;