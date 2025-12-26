import type { LayoutLoad } from './$types';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';
import { PoolService } from '$lib/components/Mining/Pool/services';
import { goto } from '$app/navigation';

export const ssr = false;
export const prerender = false;

export const load = (async ({ url, parent }) => {
	await parent();
	const poolService = new PoolService();
	const watcherInfo = await poolService.parseWatcherInfo();
	const _permissions = get(permissions);
	if (!_permissions.isLoggedIn && (watcherInfo === undefined || !watcherInfo?.viewKey)) {
		return goto('/login');
	}
	return {
		permissions: _permissions,
		wide: true,
		title: '',
		background: false
		// allowScroll: false,
		// contentPadding: 0
	};
}) satisfies LayoutLoad;
