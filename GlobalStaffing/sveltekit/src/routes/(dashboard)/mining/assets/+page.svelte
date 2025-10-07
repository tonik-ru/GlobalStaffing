<script lang="ts">
	import type { PageData } from './$types';
	import { permissions } from '$lib/services/utilities/permissions';
	import MinersDashboard3 from '$lib/components/Mining/Assets/MinersDashboard3.svelte';

	export let data: PageData;
</script>

{#if $permissions.backoffice_mining}
	<MinersDashboard3 />
{/if}
