import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'Billing Information',
		mobileView: 'modal'
	} satisfies Route.Data;
}) satisfies PageLoad;
