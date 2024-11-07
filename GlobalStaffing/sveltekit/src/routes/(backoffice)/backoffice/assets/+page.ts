import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'Assets Management'
	};
}) satisfies PageLoad;
