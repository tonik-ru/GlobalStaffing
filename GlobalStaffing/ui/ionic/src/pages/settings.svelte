<script lang="ts">
	import Settings from '../../../src/components/Settings/Settings.svelte';
	import { documentTitle, UpdateStore } from '../../../src/services/utilities/stores';

	const updateStore = new UpdateStore();

	updateStore.store = documentTitle;
	updateStore.value = 'Settings';
	updateStore.update();
</script>

<div class="container mt-4">
	<Settings />
</div>

<style>
</style>
