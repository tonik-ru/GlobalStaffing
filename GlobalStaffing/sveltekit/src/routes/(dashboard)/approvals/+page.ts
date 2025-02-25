import type { PageLoad } from './$types';
import { goto } from '$app/navigation';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';

export const load = (async ({ url, parent }) => {
	await parent();
	const _permissions = get(permissions);
	return {
		title: 'Pending Approvals',
		wide: false,
		autoScale: true,
		action: [_permissions?.isMasterUser ? { text: 'Approval Rules', callback: () => goto('/settings/security/approval') } : null]
	};
}) satisfies PageLoad;
