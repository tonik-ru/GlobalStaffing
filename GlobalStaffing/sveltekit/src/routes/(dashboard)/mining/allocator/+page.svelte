<script lang="ts">
	import type { PageData } from './$types';
	import { onDestroy } from 'svelte';
	import Allocator from '$lib/components/Mining/Allocator/Allocator.svelte';
	import { deleteParam } from '$services/utilities/urls';
	export let data: PageData;

	onDestroy(() => {
		deleteParam('type', true);
	});
</script>

<Allocator />
