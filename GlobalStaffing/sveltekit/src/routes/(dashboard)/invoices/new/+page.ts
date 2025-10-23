import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'New Invoice'
	};
}) satisfies PageLoad;
