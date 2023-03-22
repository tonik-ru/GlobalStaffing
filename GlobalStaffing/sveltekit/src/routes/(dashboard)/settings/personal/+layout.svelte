<script lang="ts">
	import type { LayoutData } from './$types';
	import { Tabs } from '../../../../services/elements';
	import { onMount } from 'svelte';
	import { accountInformation } from '../../../../services/utilities/stores';
	import { device } from '../../../../services/utilities/general';
	import { goto } from '$app/navigation';

	export let data: LayoutData;

	// let activeComponent = $activeRoute.leaf.node.name;
	let activePath: string;
	onMount(async () => {});
	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<div class="bg-white shadow-ticket msn">
	{#if $device.desktop}
		<h4 class="p-4">Personal</h4>
	{/if}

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

	<div class="px-2 px-md-4 pb-4">
		<slot />
	</div>
</div>
