import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'Mining Dashboard'
	};
}) satisfies PageLoad;
