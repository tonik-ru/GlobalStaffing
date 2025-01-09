import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'Mining Dashboard'
	};
}) satisfies PageLoad;
