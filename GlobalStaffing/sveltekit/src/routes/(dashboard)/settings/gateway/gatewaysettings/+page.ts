import type { PageLoad } from './$types';

export const load = (async () => {
	return {} satisfies Route.Data;
}) satisfies PageLoad;
