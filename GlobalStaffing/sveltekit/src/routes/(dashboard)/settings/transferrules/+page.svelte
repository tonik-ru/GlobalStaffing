<script lang="ts">
	import type { PageData } from '../$types';
	import TransferRules from '$lib/components/Settings/TransferRules/TransferRules.svelte';

	import { onDestroy } from 'svelte';
	import { getAccounts } from '$lib/components/Dashboard/services';

	export let data: PageData;

	onDestroy(async () => {
		await getAccounts({ forceNewCache: true, cache: true, cacheMaxAgeSeconds: 60 });
	});
</script>

<TransferRules />
