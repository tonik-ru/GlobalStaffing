import type { PageLoad } from './$types';
import { TransferRules } from '$lib/components/Settings/TransferRules/services';

const TransferRulesClass = new TransferRules();

export const load = (async () => {
	return {
		title: 'Auto Transfer Rules',
		mobileView: 'modal',
		action: {
			text: 'New',
			callback: () => TransferRulesClass.newTransferRule()
		} as UI.Layout.Action
	};
}) satisfies PageLoad;
