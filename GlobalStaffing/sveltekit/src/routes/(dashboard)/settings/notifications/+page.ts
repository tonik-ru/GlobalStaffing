import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'Notifications',
		mobileView: 'modal',
		autoScale:true,
		wide:false
	} satisfies Route.Data;
}) satisfies PageLoad;
