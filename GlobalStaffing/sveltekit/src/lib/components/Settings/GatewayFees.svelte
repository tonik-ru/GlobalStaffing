<script lang="ts">
	import { onMount } from 'svelte';
	import GatewayFeeSettings from './Gateway/GatewayFeeSettings.svelte';
	import { Billing } from './services';

	const coreSettings = new Billing();

	onMount(async () => {
		await coreSettings.getMerchantSettings();
	});
</script>

<GatewayFeeSettings />
