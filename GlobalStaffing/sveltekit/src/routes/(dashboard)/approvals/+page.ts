import type { PageLoad } from './$types';
import { goto } from '$app/navigation';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';

export const load = (async ({ url, parent }) => {
	
}) satisfies PageLoad;
