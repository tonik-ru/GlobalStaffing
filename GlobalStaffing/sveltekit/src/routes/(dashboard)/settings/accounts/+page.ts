import type { PageLoad } from './$types';
import { Accounts } from '$lib/components/Accounts/services';

const core = new Accounts();

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'Manage Wallets',
		mobileView: 'modal',
		action: [{ text: 'New Wallet', callback: () => core.showWizard() }]
	} satisfies Route.Data;
}) satisfies PageLoad;
