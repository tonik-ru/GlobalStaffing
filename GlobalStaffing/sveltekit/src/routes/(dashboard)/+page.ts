import type { PageLoad } from './$types';

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: '',
		autoScale:url.pathname === "/" ? false : true,
		contentPadding:url.pathname === "/" ? 4 : 4,
		background:url.pathname === "/" ? false : true
	};
}) satisfies PageLoad;
