<script lang="ts">
	import type { PageData } from './$types';
	import PendingApprovals from '$lib/components/Approvals/PendingApprovals.svelte';

	export let data: PageData;
</script>


<PendingApprovals />
