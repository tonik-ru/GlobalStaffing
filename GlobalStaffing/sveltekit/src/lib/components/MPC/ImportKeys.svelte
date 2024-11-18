<script lang="ts">
	import { Modal, Ticket, SvgIcon, Button, Input, Label, Note } from '$lib/services/elements';
	import { MPCKeysImportInterface, MPCKeysGetAllStored, MPCKeysStorageSync, MPCKeysImport } from './services';
	import { generateAndDownloadTXT } from '$lib/services/utilities/general';
	import { accountInformation } from '$lib/services/utilities/stores';
	import Dropzone from '../elements/Dropzone.svelte';
	import Storage from '$lib/services/utilities/storage';
	import { onMount } from 'svelte';

	const storage = new Storage();
	const core = new MPCKeysImport();

	$: importedKeys = [] as any[];
	onMount(async () => {});

	const handleImport = async () => {
		const imported = await core.importKeys(importedKeys);
		if (imported?.imported) {
			$MPCKeysImportInterface.open = false;
			$MPCKeysImportInterface.bbkPass = '';
		}
		// for (let key of importedKeys) {
		// 	const decoded = decodeURIComponent(key.blob);
		// 	const keys = atob(decoded);
		// 	const keysArray = keys.split('\n');
		// 	await MPCKeysStorageSync();
		// 	for (let key of keysArray) {
		// 		const keyPair = key.split('~~!!!!~~');
		// 		if (!keyPair[0]) {
		// 			continue;
		// 		}
		// 		const keyExists = storage.get(keyPair[0]);
		// 		if (!keyExists) {
		// 			storage.set(keyPair[0], keyPair[1]);
		// 		}
		// 	}
		// }
	};
</script>

<Modal bind:open={$MPCKeysImportInterface.open} title="Import Cold Wallet Keys" kind="crystal" actionText=" Import Keys" width={450} on:submit={handleImport}>
	<div class="mb-3">
		<Label text="Import Your BBK File" />
		<Dropzone accept=".bbk" uploadInstructions="Drag & drop here or click to upload (.BBK file)" optimizeImage={false} bind:acceptedFiles={importedKeys} />
		<!-- <span class="text-center db text-muted t-6 fs80">OR</span> -->
		<!-- <textarea name="mpcKeyimportTA" id="mpcKeyimportTA" class="form-control w100 fs70"></textarea> -->
	</div>
	<!-- <Input label="BBK Password *" required bind:value={$MPCKeysImportInterface.bbkPass} /> -->
</Modal>

<style>
	#mpcKeyimportTA {
		height: 100px;
		max-height: 100px;
	}
</style>
