<script lang="ts">
	import type { PageData } from './$types';
	import Dashboard from '$lib/components/Backoffice/NFT/MinersDashboard/Dashboard.svelte';

	export let data: PageData;
	data.title = 'Mining Dashboard';
</script>

<Dashboard />
