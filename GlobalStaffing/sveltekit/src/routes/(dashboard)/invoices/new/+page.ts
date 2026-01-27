import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'New Invoice'
	} satisfies Route.Data;
}) satisfies PageLoad;
