import type { LayoutLoad } from './../$types';

export const ssr = false;
export const prerender = false;

export const load = (async ({ params }) => {
	return {
		wide: false,
		pageName: '',
		layoutConfig: {
			headingAbsolutePosition: false
		}
	};
}) satisfies LayoutLoad;
