<script lang="ts">
	import type { PageData } from './$types';
	import MinersDashboard from '../../../../../components/Backoffice/NFT/MinersDashboard/MinersDashboard.svelte';

	export let data: PageData;
	data.pageName = 'Workers';
</script>

<MinersDashboard />
