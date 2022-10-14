<script lang="ts">
	//   import Settings from "../../../components/Settings/Settings.svelte";
	import { Tabs } from '../../../services/elements';
	import { onMount } from 'svelte';
	import { menus, accountInformation } from '../../../services/utilities/stores';
	import { url, goto, isActive, meta, activeRoute } from '@roxi/routify';
	import { device } from '../../../services/utilities/general';

	export let context;
	const { node } = context;

	let activeComponent = $activeRoute.leaf.node.name;
	let activePath;
	onMount(async () => {});
	const handleTabNav = () => {
		$goto(activePath);
	};
</script>

<div class="bg-white shadow-ticket msn">
	{#if $device.desktop}
		<h4 class="p-4">Security</h4>
	{/if}

	<Tabs
		sub
		full={false}
		tabs={[
			// { name: 'User', path: './user', title: 'User', icon: 'shield' },
			// { name: 'Verification', path: './verification', title: 'Verification', icon: 'payees' },
			// { name: 'History', title: 'History', icon: 'commenting-o' },
			{
				name: 'Approval',
				path: './approval',
				title: 'Approval',
				icon: 'table',
				visibility: $accountInformation.isMasterUser,
			},
			{ name: 'Devices', path: './devices', title: 'Devices', icon: 'invest' },
			{ name: 'Activity', path: './activity', title: 'Activity', icon: 'table' },
		]}
		bind:activeComponent
		bind:activePath
		on:select={handleTabNav} />

	<div class="px-2 px-md-4 pb-4">
		<slot options={{ noScroll: true }} />
	</div>
</div>
