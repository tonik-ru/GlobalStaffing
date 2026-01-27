import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		wide: true,
		title: 'Helpdesk'
	} satisfies Route.Data;
}) satisfies PageLoad;
