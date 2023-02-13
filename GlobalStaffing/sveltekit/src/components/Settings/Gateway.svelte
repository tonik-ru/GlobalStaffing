<script lang="ts">
	import { onMount } from 'svelte';
	import { Button, Tabs } from '../../services/elements';
	import GatewayActivity from './Gateway/GatewayActivity.svelte';
	import GatewayFeeSettings from './Gateway/GatewayFeeSettings.svelte';
	import GatewaySettings from './Gateway/GatewaySettings.svelte';
	import { Billing, SettingsInterface } from './services';

	const coreSettings = new Billing();
	export let activeComponent: any = 'Activity';
	$: console.log(activeComponent);
	let tabs = ['Activity', 'Settings', 'FeeSettings'];
	onMount(async () => {
		await coreSettings.getMerchantSettings();
		if (!tabs.includes(activeComponent)) {
			activeComponent = 'Activity';
		}
	});
</script>

<div class="bg-white shadow-ticket msn">
	<h4 class="p-4">Gateway</h4>

	<Tabs
		sub
		tabs={[
			{ name: 'Activity', title: 'Activity' },
			{ name: 'Settings', title: 'Settings' },
			{ name: 'FeeSettings', title: 'Fee Settings' },
		]}
		on:select
		bind:activeComponent
	/>

	<div class="px-2 px-md-4 pb-4">
		{#if activeComponent == 'Activity'}
			<GatewayActivity />
		{/if}

		{#if activeComponent == 'Settings'}
			<GatewaySettings />
		{/if}

		{#if activeComponent == 'FeeSettings'}
			<GatewayFeeSettings />
		{/if}
	</div>
</div>
