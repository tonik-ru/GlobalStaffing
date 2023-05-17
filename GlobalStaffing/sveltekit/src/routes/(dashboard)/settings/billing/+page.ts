import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		wide: false,
		title: 'Billing Information'
	};
}) satisfies PageLoad;
