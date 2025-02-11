import type { PageLoad } from './$types';
import { route } from '$lib/services/utilities/stores';
import { get } from 'svelte/store';

export const load = (async ({ url, parent }) => {
	await parent();
	const _route = get(route);
	_route.isPublic = true;
	route.set(_route);
	return {
		wide: false,
		title: 'Invoice'
	};
}) satisfies PageLoad;
