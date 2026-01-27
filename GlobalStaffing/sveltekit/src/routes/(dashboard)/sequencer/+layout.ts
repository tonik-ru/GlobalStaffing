import type { LayoutLoad } from './$types';

export const load = (async () => {
	return {
		wide: true,
		allowScroll: false,
		contentPadding: 0
	} satisfies Route.Data;
}) satisfies LayoutLoad;
