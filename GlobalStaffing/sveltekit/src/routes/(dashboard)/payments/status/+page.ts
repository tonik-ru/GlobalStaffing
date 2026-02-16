import type { PageLoad } from './$types';
import { PaymentsStore } from '$lib/components/Payments3/services';
import { get } from 'svelte/store';
import { goto } from '$app/navigation';

export const load = (async () => {
	const paymentsStore = get(PaymentsStore);
	return {
		allowScroll: true,
		allowScrollMobile: true,
		actionMobile: [{ icon: 'close', callback: () => goto('/') }]
	} satisfies Route.Data;
}) satisfies PageLoad;
