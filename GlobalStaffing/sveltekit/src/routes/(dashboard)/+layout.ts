import type { LayoutLoad } from './$types';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';

export const ssr = false;
export const prerender = false;

export const load = (async (a) => {
	
	const _permissions = get(permissions);

	const parent = await a.parent();
	return  {
		permissions: _permissions,
		wide: false,
		title: ''
	}
}) satisfies LayoutLoad;
