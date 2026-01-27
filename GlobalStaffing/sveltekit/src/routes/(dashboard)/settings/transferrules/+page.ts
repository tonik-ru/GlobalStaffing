import type { PageLoad } from './$types';
import { TransferRules } from '$lib/components/Settings/TransferRules/services';

const TransferRulesClass = new TransferRules();

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'Auto Transfer Rules',
		mobileView: 'modal',
		action: [{ text: 'New Rule', callback: () => TransferRulesClass.newTransferRule() }]
	} satisfies Route.Data;
}) satisfies PageLoad;
