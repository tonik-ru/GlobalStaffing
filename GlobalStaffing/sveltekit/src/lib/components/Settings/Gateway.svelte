<script lang="ts">
	import { onMount } from 'svelte';
	import GatewayActivity from './Gateway/GatewayActivity.svelte';
	import { Billing } from './services';

	const coreSettings = new Billing();

	onMount(async () => {
		await coreSettings.getMerchantSettings();
	});
</script>

<GatewayActivity />
