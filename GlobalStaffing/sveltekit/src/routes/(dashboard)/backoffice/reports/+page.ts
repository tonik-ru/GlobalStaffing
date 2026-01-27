import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		wide: true,
		contentPadding: 6,
		title: 'Reports'
	} satisfies Route.Data;
}) satisfies PageLoad;
