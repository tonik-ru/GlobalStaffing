import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		wide: true,
		title: 'Activity'
	};
}) satisfies PageLoad;
