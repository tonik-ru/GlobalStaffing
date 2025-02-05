import type { LayoutLoad } from './$types';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';

const $permissions = get(permissions);

export const load = (async () => {
	return {
		mobileView: 'modal',
		title: 'Gas Station',
		autoScale:true,
		wide:false,
		tabs: [
			{ route: '/settings/gas', routeName: 'gas', title: 'Spend' },
			{ route: '/settings/gas/details', routeName: 'details', title: 'Details' }
		] as UI.tabs[]
	};
}) satisfies LayoutLoad;
