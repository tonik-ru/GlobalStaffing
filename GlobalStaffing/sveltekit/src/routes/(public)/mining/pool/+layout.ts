import type { LayoutLoad } from './$types';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';
import { PoolService } from '$lib/components/Mining/Pool/services';
import { goto } from '$app/navigation';

export const ssr = false;
export const prerender = false;

export const load = (async ({ url, parent }) => {
	console.log('load mining/pool', url);
	await parent();
	const poolService = new PoolService();
	// const watcherInfo = await poolService.parseWatcherInfo();
	const _permissions = get(permissions);
	if (!_permissions.isLoggedIn && (!url.searchParams.get('viewKey') || !url.searchParams.get('poolId') || !url.searchParams.get('userID'))) {
		return goto('/login');
	} else if (_permissions.isLoggedIn && url.searchParams.get('viewKey') && url.searchParams.get('poolId') && url.searchParams.get('userID')) {
		return goto('/mining/pool', { replaceState: true, noScroll: true });
	}
	return {
		permissions: _permissions,
		wide: true,
		title: '',
		background: false,
		contentPadding: 0,
		contentPaddingMobile: 0
		// allowScroll: false,
		// contentPadding: 0
	} satisfies Route.Data;
}) satisfies LayoutLoad;
