import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		wide: true,
		title: 'Billing Information'
	};
}) satisfies PageLoad;
