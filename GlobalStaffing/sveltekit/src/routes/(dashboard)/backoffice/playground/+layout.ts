import type { LayoutLoad } from './$types';

export const load = (async () => {
    return {
		title: 'Playground'
	} satisfies Route.Data;
}) satisfies LayoutLoad;