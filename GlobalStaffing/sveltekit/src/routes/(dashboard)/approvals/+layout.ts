import type { LayoutLoad } from './$types';
import { get } from 'svelte/store';
import { permissions } from '$lib/services/utilities/permissions';
import { goto } from '$app/navigation';

export const load = (async ({ url, parent }) => {
	await parent();
	const _permissions = get(permissions);
	return {
		title: 'Pending Approvals',
		wide: true,
		autoScale: true,
		contentPadding: 0,
		contentPaddingMobile: 0,
		allowScroll: false,
		allowScrollMobile: true,
		action: [_permissions?.isMasterUser ? { text: 'Approval Rules', kind: 'default', callback: () => goto('/settings/security/approval') } : null]
		// tabs: [
		// 	{ name: 'Transactions', route: '/approvals', routeName: 'transactions', title: 'Transaction Approvals' },
		// 	{ name: 'Others', route: '/approvals/others', routeName: 'others', title: 'Other Approvals' }
		// ]
	} satisfies Route.Data;
}) satisfies LayoutLoad;
