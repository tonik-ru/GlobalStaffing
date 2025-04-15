import type { PageLoad } from './$types';

export const load = (async ({ url, parent }) => {
	await parent();
	return {
		title: '',
		autoScale: url.pathname === '/' ? false : true,
		contentPadding: url.pathname === '/' ? 4 : 4,
		contentPaddingMobile: url.pathname === '/' ? 0 : 3,
		background: url.pathname === '/' ? false : true,
		isDashboard: true
	};
}) satisfies PageLoad;
