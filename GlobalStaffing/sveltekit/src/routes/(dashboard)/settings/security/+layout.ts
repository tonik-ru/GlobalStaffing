import type { LayoutLoad } from './$types';

export const load = (async () => {
	return {
		mobileView: 'modal'
	};
}) satisfies LayoutLoad;
