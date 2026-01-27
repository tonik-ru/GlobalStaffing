import type { PageLoad } from './$types';

export const load = (async ({ params }) => {
	return {
		slug: params.slug
	} satisfies Route.Data;
}) satisfies PageLoad;
