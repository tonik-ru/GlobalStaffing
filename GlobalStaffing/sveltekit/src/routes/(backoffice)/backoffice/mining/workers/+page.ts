import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'Workers',
		headingAbsolutePosition: false
	};
}) satisfies PageLoad;
