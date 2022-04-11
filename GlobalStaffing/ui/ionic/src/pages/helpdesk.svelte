<script lang="ts">
	import Helpdesk from '../../../src/components/Helpdesk/Helpdesk.svelte';
	import { documentTitle, UpdateStore } from '../../../src/services/utilities/stores';

	const updateStore = new UpdateStore();

	updateStore.store = documentTitle;
	updateStore.value = 'HelpDesk';
	updateStore.update();
</script>

<Helpdesk />

<style>
</style>
