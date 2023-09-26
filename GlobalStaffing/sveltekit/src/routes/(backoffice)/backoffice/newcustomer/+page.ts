import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'New Customer'
	};
}) satisfies PageLoad;
