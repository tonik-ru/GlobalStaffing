import type { LayoutLoad } from './$types';

export const load = (async (a) => {
	const parent = await a.parent();
	return {
		mobileView: 'modal',
		title: 'Security',
		tabs: [
			{ route: '/settings/security/access', routeName: 'access', title: 'Access' },
			{
				route: '/settings/security/approval',
				routeName: 'approval',
				title: 'Approval',
				visibility:parent?.permissions?.isMasterUser
			},
			{ route: '/settings/security/devices', routeName: 'devices', title: 'Devices' },
			{ route: '/settings/security/activity', routeName: 'activity', title: 'Activity' }
		]
	};
}) satisfies LayoutLoad;
