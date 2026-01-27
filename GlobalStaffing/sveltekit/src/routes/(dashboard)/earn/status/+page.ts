import type { PageLoad } from './$types';
import { PaymentsStore } from '$lib/components/Payments3/services';
import { get } from 'svelte/store';
import { redirect } from '@sveltejs/kit';
import { isProduction } from '$services/utilities/general';
export const load = (async () => {
	// const paymentsStore = get(PaymentsStore);
	// if (!paymentsStore.transactionResults?.transactionID && isProduction) {
	// 	return redirect(302, '/payments');
	// }
	return {
		allowScroll: true
	} satisfies Route.Data;
}) satisfies PageLoad;
