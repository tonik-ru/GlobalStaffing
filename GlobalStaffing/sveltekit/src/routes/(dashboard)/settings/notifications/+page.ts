import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'Notifications'
	};
}) satisfies PageLoad;
