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
		const imported = await core.importKeys({ keys: importedKeys, announceResult: false, seekKey: '', importedByFile: false, storeKey: false });
		if (imported?.imported) {
			$MPCKeysImportInterface.open = false;
			$MPCKeysImportInterface.bbkPass = '';
		}
	};
</script>

<Modal bind:open={$MPCKeysImportInterface.open} title="Import Cold Wallet Keys" kind="crystal" actionText=" Import Keys" width={450} on:submit={handleImport}>
	<div class="mb-3">
		<Label text="Import Your BBK File" />
		<Dropzone accept=".bbk" uploadInstructions="Drag & drop here or click to upload (.BBK file)" optimizeImage={false} bind:acceptedFiles={importedKeys} />
	</div>
</Modal>

<style>
	#mpcKeyimportTA {
		height: 100px;
		max-height: 100px;
	}
</style>
