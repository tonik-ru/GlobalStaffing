<script lang="ts">
	import type { LayoutData } from './$types';
	import { Tabs } from '$lib/services/elements';
	import { onMount } from 'svelte';
	import { goto } from '$app/navigation';
	import ContentFrame from '$lib/layouts/ContentFrame.svelte';

	export let data: LayoutData;

	let activePath: string;
	onMount(async () => {});
	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<slot />
