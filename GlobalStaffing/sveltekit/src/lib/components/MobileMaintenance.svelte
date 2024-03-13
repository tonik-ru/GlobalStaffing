<script lang="ts">
	import { device } from '$lib/services/utilities/general';
	import Storage from '$lib/services/utilities/storage';
	import { ModalCreate } from '$lib/components/modals/modalHandler';
	import { onMount } from 'svelte';

	const storage = new Storage();

	onMount(async () => {
		if (!$device.desktop && !storage.getCookie('mobileMaint')) {
			tempShowMobileMaintaince();
		}
	});

	const tempShowMobileMaintaince = async () => {
		const modal = new ModalCreate();
		modal.modalKind = 'warning';
		modal.modalOpen = true;
		modal.modalTitle = 'Mobile Maintenance';
		modal.modalHTML = `App might be unstable during maintenance.<br/><b>It is recommended that you use desktop version instead.</b>`;
		modal.modalActionText = 'OK';
		modal.modalProps = { singleAction: true };
		modal.modalOnClose = () => {
			storage.setCookie('mobileMaint', '1', 60 * 60);
		};
		modal.create();
	};
</script>
