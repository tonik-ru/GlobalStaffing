import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		wide: true,
		title: 'Announcements'
	};
}) satisfies PageLoad;
