<script lang="ts">
	import type { PageData } from './$types';
	import { onMount } from 'svelte';
	import UiTester from '../../../components/UITester.svelte';

	export let data: PageData;

	let isMounted = false;

	onMount(() => {
		if (location.origin.includes('localhost') || location.origin.includes('globaltest')) {
			isMounted = true;
		} else {
			isMounted = false;
		}
	});
</script>

{#if isMounted}
	<UiTester />
{:else}
	<h2>Page Not Available</h2>
{/if}
