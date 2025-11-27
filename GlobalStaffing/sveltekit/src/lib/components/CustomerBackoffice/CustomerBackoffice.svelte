<script lang="ts">
	import { onMount } from 'svelte';
	import { CustomerAccountsServices } from './services';
	import VirtualList2Unframed from '$lib/components/elements/VirtualList2Unframed.svelte';
	const services = new CustomerAccountsServices();
	onMount(async () => {
		const data = await services.loadCustomerAccounts();
		console.log(data);
	});
</script>

test
