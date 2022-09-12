<script lang="ts">
	import { onMount } from 'svelte';
	// import Header from '../../../src/components/Header/Header.svelte';
	// import { ModalHandler } from '../../../src/services/elements';
	// import { documentTitle, UpdateStore } from '../../../src/services/utilities/stores';

	// const updateTitle = () => {
	// 	const pathname = window.location.pathname;
	// 	let title = '';
	// 	switch (pathname) {
	// 		case '/':
	// 		case '/wallets':
	// 			title = 'Dashboard';
	// 			break;
	// 		case '/settings':
	// 			title = 'Settings';
	// 			break;
	// 		case '/invoices':
	// 			title = 'Invoices';
	// 			break;
	// 		case '/helpdesk':
	// 			title = 'HelpDesk';
	// 			break;
	// 		default:
	// 			title = '';
	// 			break;
	// 	}
	// 	const updateStore = new UpdateStore();

	// 	updateStore.store = documentTitle;
	// 	updateStore.value = title;
	// 	updateStore.update();
	// };

	// onMount(() => {
	// 	updateTitle();
	// });
</script>

<!-- <Header /> -->
<slot />
<!-- <ModalHandler uniqueID={1} /> -->
