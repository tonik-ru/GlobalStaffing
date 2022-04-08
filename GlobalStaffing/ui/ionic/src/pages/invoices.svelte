<script lang="ts">
	import Invoices from '../../../src/components/Invoices/Invoices.svelte';
	import { documentTitle, UpdateStore } from '../../../src/services/utilities/stores';

	const updateStore = new UpdateStore();

	updateStore.store = documentTitle;
	updateStore.value = 'Invoices';
	updateStore.update();
</script>

<Invoices />

<style>
</style>
