import type { LayoutData } from './$types';

export const load = (async () => {
	return {
		title: 'Gateway',
		mobileView: 'modal',
		tabs: [
			{ name: 'Activity', route: '/settings/gateway', routeName: 'gateway', title: 'Activity' },
			{ name: 'Settings', route: '/settings/gateway/gatewaysettings', routeName: 'gatewaysettings', title: 'Settings' },
			{ name: 'Fees', route: '/settings/gateway/fees', routeName: 'fees', title: 'Fees' }
		] as UI.tabs[]
	} satisfies Route.Data;
}) satisfies LayoutData;
