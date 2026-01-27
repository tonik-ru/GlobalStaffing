import type { LayoutLoad } from './$types';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';

export const load = (async ({url, parent}) => {
	await parent();
	const _permissions = get(permissions);
	return {
		mobileView: 'modal',
		title: 'Security',
		autoScale:true,
		tabs: [
			{ route: '/settings/security/access', routeName: 'access', title: 'Access' },
			{
				route: '/settings/security/approval',
				routeName: 'approval',
				title: 'Approval',
				visibility: _permissions?.isMasterUser
			},
			{ route: '/settings/security/devices', routeName: 'devices', title: 'Devices' },
			{ route: '/settings/security/activity', routeName: 'activity', title: 'Activity' }
		]
	} satisfies Route.Data;
}) satisfies LayoutLoad;
