import type { LayoutLoad } from './$types';

export const load = (async () => {
	return {
		wide: true
	};
}) satisfies LayoutLoad;
