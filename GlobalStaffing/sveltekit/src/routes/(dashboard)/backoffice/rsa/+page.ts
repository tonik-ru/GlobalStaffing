import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'RSA Key Pair Generate'
	} satisfies Route.Data;
}) satisfies PageLoad;
