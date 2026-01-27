import type { PageLoad } from './$types';

export const load = (async ({ url, parent }) => {
	await parent();
	return {
		title: '',
		autoScale: url.pathname === '/' ? false : true,
		contentPadding: url.pathname === '/' ? 6 : 6,
		contentPaddingMobile: url.pathname === '/' ? 0 : 5,
		background: url.pathname === '/' ? false : true,
		isDashboard: true
	} satisfies Route.Data;
}) satisfies PageLoad;
