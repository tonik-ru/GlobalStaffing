<script lang="ts">
	import type { PageData } from './$types';
	import { onDestroy } from 'svelte';
	import Invoice from '$lib/components/Mining/Invoice/Invoice.svelte';
	import { deleteParam } from '$services/utilities/urls';
	export let data: PageData;

	onDestroy(() => {
		deleteParam('type', true);
	});
</script>

<Invoice />
