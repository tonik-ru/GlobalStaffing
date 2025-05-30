<script lang="ts">
	import type { PageData } from '../$types';
	import TransferRules from '$lib/components/Settings/TransferRules/TransferRules.svelte';

	import { onDestroy } from 'svelte';
	import { getAccounts, DashboardGroups } from '$lib/components/Dashboard/services';

	export let data: PageData;

	const _DashboardGroups = new DashboardGroups();

	onDestroy(async () => {
		await getAccounts({ forceNewCache: true, cache: true });
		await _DashboardGroups.initGroups();
	});
</script>

<TransferRules />
