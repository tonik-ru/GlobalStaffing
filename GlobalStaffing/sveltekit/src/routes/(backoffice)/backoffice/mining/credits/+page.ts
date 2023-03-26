import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'Credits',
		layoutConfig: {
			headingAbsolutePosition: true
		}
	};
}) satisfies PageLoad;
