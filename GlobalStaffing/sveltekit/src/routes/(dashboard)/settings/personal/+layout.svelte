<script lang="ts">
	import type { LayoutData } from './$types';
	import { Tabs } from '$lib/services/elements';
	import { onMount } from 'svelte';
	import { accountInformation } from '$lib/services/utilities/stores';
	import { device } from '$lib/services/utilities/general';
	import { goto } from '$app/navigation';
	import ContentFrame from '$lib/layouts/ContentFrame.svelte';

	export let data: LayoutData;

	// let activeComponent = $activeRoute.leaf.node.name;
	let activePath: string;
	onMount(async () => {});
	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<ContentFrame title="Personal">
	<svelte:fragment slot="tabs">
		<Tabs
			sub
			full={false}
			tabs={[
				{ name: 'User', route: '/settings/personal/user', routeName: 'user', title: 'User Information' },
				{ name: 'Appearance', route: '/settings/personal/appearance', routeName: 'appearance', title: 'Appearance' }
			]}
			bind:activePath
			on:select={handleTabNav}
		/>
	</svelte:fragment>
	<slot />
</ContentFrame>

<!-- <div class="bg-white shadow-ticket msn">
	{#if $device.desktop}
		<h4 class="p-4">Personal</h4>
	{/if}

	<div class="px-2 px-md-4 pb-4">
		<slot />
	</div>
</div> -->
