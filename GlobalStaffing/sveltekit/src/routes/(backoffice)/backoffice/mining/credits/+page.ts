import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		pageName: 'Credits',
		layoutConfig: {
			headingAbsolutePosition: true
		}
	};
}) satisfies PageLoad;
