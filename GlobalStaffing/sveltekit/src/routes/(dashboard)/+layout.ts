import type { LayoutLoad } from './$types';
export const ssr = false;
export const prerender = false;

export const load = (async (a) => {
	
	const parent = await a.parent();
	return  {
		permissions: parent.permissions,
		wide: false,
		title: ''
	}
}) satisfies LayoutLoad;
