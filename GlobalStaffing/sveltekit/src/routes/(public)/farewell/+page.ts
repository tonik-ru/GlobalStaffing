import type { PageLoad } from './$types';
import { userLogoff } from '$lib/components/Login/services';

export const load = (async () => {
	await userLogoff({ allowPublic: true, auto: false, force: false, refresh: false });
	return {};
}) satisfies PageLoad;
