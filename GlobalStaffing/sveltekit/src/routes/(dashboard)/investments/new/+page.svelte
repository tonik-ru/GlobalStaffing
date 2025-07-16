<script lang="ts">
	import type { PageData } from './$types';
	import { onDestroy } from 'svelte';
	import NewInvestment from '$lib/components/Investments/NewInvestment.svelte';
	import { deleteParam } from '$services/utilities/urls';
	export let data: PageData;

	onDestroy(() => {
		deleteParam('type', true);
	});
</script>

<NewInvestment />
