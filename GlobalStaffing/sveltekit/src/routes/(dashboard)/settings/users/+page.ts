import type { PageLoad } from './$types';
import { UserSettings } from '$lib/components/Settings/services';

const $UserSettings = new UserSettings();

export const load = (async () => {
	return {
		title: 'Users',
		mobileView: 'modal',
		action: {
			text: 'Invite',
			callback: () => $UserSettings.openUser(1)
		} as UI.Layout.Action
	};
}) satisfies PageLoad;
