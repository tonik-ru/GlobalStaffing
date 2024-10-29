import type { PageLoad } from './$types';
import { Accounts } from '$lib/components/Accounts/services';

const core = new Accounts();

export const load = (async () => {
	return {
		title: 'Manage Wallets',
		mobileView: 'modal',
		action: {
			text: 'New',
			callback: () => core.showWizard()
		} as UI.Layout.Action
	};
}) satisfies PageLoad;
