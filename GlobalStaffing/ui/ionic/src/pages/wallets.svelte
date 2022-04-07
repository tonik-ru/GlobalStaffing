<script lang="ts">
	import Dashboard from '../../../src/components/Dashboard/Dashboard.svelte';
	import { documentTitle, UpdateStore } from '../../../src/services/utilities/stores';

	const updateStore = new UpdateStore();

	updateStore.store = documentTitle;
	updateStore.value = 'Dashboard';
	updateStore.update();
</script>

<Dashboard />

<style>
</style>
