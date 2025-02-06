import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		allowBodyScroll:true,
	};
}) satisfies PageLoad;
