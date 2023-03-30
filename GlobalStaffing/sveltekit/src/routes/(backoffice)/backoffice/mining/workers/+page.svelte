<script lang="ts">
	import type { PageData } from './$types';
	import MinersDashboard from '$lib/components/Backoffice/NFT/MinersDashboard/MinersDashboard.svelte';

	export let data: PageData;
	data.title = 'Workers';
</script>

<MinersDashboard />
