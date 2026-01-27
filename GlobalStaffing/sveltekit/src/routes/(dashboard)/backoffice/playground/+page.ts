import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {} satisfies Route.Data;
}) satisfies PageLoad;
