import type { PageLoad } from './$types';
import { IntegrationsServices } from '$lib/components/Integrations/services';

const core = new IntegrationsServices();

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'Manage Integrations',
		mobileView: 'modal',
		action: [{ text: 'New Integration', callback: () => core.openAdd() }]
	};
}) satisfies PageLoad;
