import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		mobileView: 'modal',
		title: 'Quickbooks'
	};
}) satisfies PageLoad;
