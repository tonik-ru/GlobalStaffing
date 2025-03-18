import type { PageLoad } from './$types';
import { PaymentsPageInit } from '$lib/components/Payments2/services';

export const load = (async ({url, parent, route}) => {
	const parentData = await parent();
	return {
		
	};
}) satisfies PageLoad;
