import type { PageLoad } from './$types';

export const load = (async () => {
	return {
		title: 'RSA Key Pair Generate'
	};
}) satisfies PageLoad;
