import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'Workers',
		layoutConfig: {
			headingAbsolutePosition: true
		}
	};
}) satisfies PageLoad;
