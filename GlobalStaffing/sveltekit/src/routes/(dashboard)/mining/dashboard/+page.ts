import type { PageLoad } from './$types';

export const load = (async ({ url, parent }) => {
	await parent();
	return {
		title: 'Assets Dashboard',
		wide: true
	} satisfies Route.Data;
}) satisfies PageLoad;
