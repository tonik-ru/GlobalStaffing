import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		mobileView: 'modal',
		title: 'Quickbooks'
	} satisfies Route.Data;
}) satisfies PageLoad;
