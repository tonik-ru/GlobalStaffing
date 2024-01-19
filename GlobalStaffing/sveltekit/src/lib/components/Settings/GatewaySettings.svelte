<script lang="ts">
	import { onMount } from 'svelte';
	import GatewaySettings from './Gateway/GatewaySettings.svelte';
	import { Billing } from './services';

	const coreSettings = new Billing();

	onMount(async () => {
		await coreSettings.getMerchantSettings();
	});
</script>

<GatewaySettings />
