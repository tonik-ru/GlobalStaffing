import type { LayoutLoad } from './$types';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';

export const ssr = false;
export const prerender = false;

export const load = (async ({ url, parent }) => {
	await parent();

	const _permissions = get(permissions);
	return {
		permissions: _permissions,
		wide: true,
		title: '',
		background: false
		// allowScroll: false,
		// contentPadding: 0
	};
}) satisfies LayoutLoad;
