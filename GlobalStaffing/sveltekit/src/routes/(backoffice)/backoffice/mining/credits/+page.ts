import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'Credits',
		headingAbsolutePosition: true
	};
}) satisfies PageLoad;
