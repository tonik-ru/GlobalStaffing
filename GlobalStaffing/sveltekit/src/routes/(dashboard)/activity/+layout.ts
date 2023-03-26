import type { LayoutLoad } from './$types';

export const load = (async () => {
	return {
		wide: true,
		title: 'Activity'
	};
}) satisfies LayoutLoad;
