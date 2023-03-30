<script lang="ts">
	import type { PageData } from './$types';
	import Quickbooks from '$lib/components/Transactions/Quickbooks.svelte';

	export let data: PageData;
</script>

<Quickbooks />
