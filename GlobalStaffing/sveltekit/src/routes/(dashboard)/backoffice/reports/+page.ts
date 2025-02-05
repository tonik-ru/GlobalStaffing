import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		wide: true,
		contentPadding: 4,
		title: 'Reports'
	};
}) satisfies PageLoad;
