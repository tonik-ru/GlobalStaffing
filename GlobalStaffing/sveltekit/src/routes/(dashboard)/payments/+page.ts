import type { PageLoad } from './$types';

export const load = (async ({url, parent, route}) => {
	const parentData = await parent();
	return {
		
	} satisfies Route.Data;
}) satisfies PageLoad;
