import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		wide: false,
		title: 'Auto Transfer Rules'
	};
}) satisfies PageLoad;
