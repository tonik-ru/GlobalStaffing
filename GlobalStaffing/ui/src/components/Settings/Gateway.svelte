<script lang="ts">
	import { onMount } from 'svelte';
	import { Button, Tabs } from '../../services/elements';
	import GatewayActivity from './Gateway/GatewayActivity.svelte';
	import GatewayFeeSettings from './Gateway/GatewayFeeSettings.svelte';
	import GatewaySettings from './Gateway/GatewaySettings.svelte';
	import { Billing, SettingsInterface } from './services';

	const coreSettings = new Billing();
	export let activeComponent: any = 'Activity';

	onMount(async () => {
		await coreSettings.getMerchantSettings();
		// console.log($SettingsInterface.data.gateway);
	});
</script>

<div class="bg-white shadow-ticket msn">
	<h4 class="p-4">Gateway</h4>

	<Tabs
		sub
		tabs={[
			{ name: 'Activity', title: 'Activity' },
			{ name: 'Settings', title: 'Settings' },
			{ name: 'Fee Settings', title: 'FeeSettings' },
		]}
		on:select
		bind:activeComponent />

	<div class="px-4 pb-4">
		{#if activeComponent == 'Activity'}
			<GatewayActivity />
		{/if}

		{#if activeComponent == 'Settings'}
			<GatewaySettings />
		{/if}

		{#if activeComponent == 'Fee Settings'}
			<GatewayFeeSettings />
		{/if}
	</div>
</div>
