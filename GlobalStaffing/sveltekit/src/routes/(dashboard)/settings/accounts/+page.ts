import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'Manage Wallets & Apps',
		action: {
			text: 'New',
			callback: () => alert(1)
		} as UI.Layout.Action
	};
}) satisfies PageLoad;
