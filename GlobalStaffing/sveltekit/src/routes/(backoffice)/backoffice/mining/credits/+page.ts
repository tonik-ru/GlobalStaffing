import type { PageLoad } from './$types';
import { Credits } from '$lib/components/Backoffice/NFT/MinersDashboard/services';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';
import { RecurringModals } from '$lib/components/modals/recurringModals';

const _Credits = new Credits();
const _RecurringModals = new RecurringModals();

const handleIssueNewCredit = () => {
	const _permissions = get(permissions);
	if (_permissions.transfer) {
		_Credits.issueNewCredit();
	} else {
		_RecurringModals.noPermissions();
	}
};

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'Credits',
		action: [{ text: 'Issue Credit', callback: handleIssueNewCredit }]
	};
}) satisfies PageLoad;
