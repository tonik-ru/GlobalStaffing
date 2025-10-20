import type { PageLoad } from './$types';
import { goto } from '$app/navigation';

export const load = (async () => {
	return {
		wide: true,
		title: 'Prepayment',
		titleDesktop: false,
		contentPadding: 0,
		background: false
	};
}) satisfies PageLoad;
