import type { LayoutLoad } from './$types';

export const load = (async () => {
	return {
		mobileView: 'modal',
		title: 'Personal',
		autoScale:true,
		tabs: [
			{ name: 'User', route: '/settings/personal/user', routeName: 'user', title: 'User Information' },
			{ name: 'Appearance', route: '/settings/personal/appearance', routeName: 'appearance', title: 'Appearance' }
		]

	} satisfies Route.Data;
}) satisfies LayoutLoad;
