import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'Assets',
		wide:true,
	};
}) satisfies PageLoad;
