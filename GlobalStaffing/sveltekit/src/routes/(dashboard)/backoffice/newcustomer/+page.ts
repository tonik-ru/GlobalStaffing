import type { PageLoad } from './$types';

export const load = (async ({ url, parent }) => {
	await parent();
	return {
		title: 'New Customer Account'
	} satisfies Route.Data;
}) satisfies PageLoad;
