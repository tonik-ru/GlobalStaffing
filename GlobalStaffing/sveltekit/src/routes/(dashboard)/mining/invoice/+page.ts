import type { PageLoad } from './$types';
import { goto } from '$app/navigation';

export const load = (async () => {
	return {
		wide: true,
		title: 'Invoice Generator',
		titleDesktop: false,
		contentPadding: 0,
		background: false,
		action: [
			{
				text: 'Cancel',
				kind: 'default ',
				callback: () => goto('/earn')
			}
		]
	};
}) satisfies PageLoad;
