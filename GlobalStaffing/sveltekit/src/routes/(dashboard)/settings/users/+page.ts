import type { PageLoad } from './$types';
import { UserSettings } from '$lib/components/Settings/services';

const $UserSettings = new UserSettings();

export const load = (async ({url, parent}) => {
	await parent();
	return {
		title: 'Users',
		mobileView: 'modal',
		wide:false,
		action: [{ text: 'Invite New User', callback: () => $UserSettings.openUser(1) }]
	} satisfies Route.Data;
}) satisfies PageLoad;
