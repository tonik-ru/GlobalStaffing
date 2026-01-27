import type { PageLoad } from './$types';

export const load = (async ({ url, parent }) => {
	await parent();
	return {
		title: 'Customer Accounts',
		wide: true
	} satisfies Route.Data;
}) satisfies PageLoad;
