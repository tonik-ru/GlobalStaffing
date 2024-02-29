import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'Playground'
	};
}) satisfies PageLoad;
