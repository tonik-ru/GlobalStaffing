import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'Edit Invoice'
	} satisfies Route.Data;
}) satisfies PageLoad;
