import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		pageName: 'Mining Dashboard'
	};
}) satisfies PageLoad;
