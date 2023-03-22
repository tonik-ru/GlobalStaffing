<script lang="ts">
	import type { PageData } from './$types';
	import { onMount } from 'svelte';
	import UiTester from '../../../components/UITester.svelte';
	import { page } from '$app/stores';

	let isMounted = false;

	onMount(() => {
		if (location.origin.includes('localhost') || location.origin.includes('globaltest')) {
			isMounted = true;
		} else {
			isMounted = false;
		}
	});

	export let data: PageData;
	data.wide = false;
</script>

{#if isMounted}
	<UiTester />
{:else}
	<h2>Page Not Available</h2>
{/if}
