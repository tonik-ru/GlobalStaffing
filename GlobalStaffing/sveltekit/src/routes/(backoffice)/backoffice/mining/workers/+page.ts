import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		pageName: 'Workers',
		layoutConfig: {
			headingAbsolutePosition: true
		}
	};
}) satisfies PageLoad;
