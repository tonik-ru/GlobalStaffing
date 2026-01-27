import type { PageLoad } from './$types';
import { userLogoff } from '$lib/components/Login/services';

export const load = (async () => {
	await userLogoff({ allowPublic: true, auto: false, force: false, refresh: false }, 'farewell.ts 5');
	return {} satisfies Route.Data;
}) satisfies PageLoad;
