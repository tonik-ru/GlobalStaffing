import type { PageLoad } from './$types';

export const load = (async () => {
    return {
        autoScale:true,
        title:"Settings"
    } satisfies Route.Data;
}) satisfies PageLoad;