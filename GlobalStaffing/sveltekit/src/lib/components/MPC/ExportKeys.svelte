<script lang="ts">
	import { Modal, Ticket, SvgIcon, Button, Input, Label, Note } from '$lib/services/elements';
	import { MPCKeysExportInterface, MPCKeysGetAllStored, MPCKeysExport } from './services';
	import { AesEncryptor } from '$lib/services/mpcWallet/services/aesEncryptor';
	import { generateAndDownloadTXT } from '$lib/services/utilities/general';
	import { accountInformation } from '$lib/services/utilities/stores';
	import Storage from '$lib/services/utilities/storage';
	import { onMount } from 'svelte';
	import { arrayBufferToBase64 } from '$lib/services/utilities/converter';

	const storage = new Storage();
	const core = new MPCKeysExport();

	let keys: Storage.LocalStorage[] = [];
	$: selectedKeys = [] as any[];
	onMount(async () => {
		keys = await MPCKeysGetAllStored();
		for (let key of keys) {
			selectedKeys.push(false);
		}
	});

	const handleSelectAll = () => {
		if (selectedKeys.filter((key) => key === true).length === selectedKeys.length) {
			for (let i = 0; i < selectedKeys.length; i++) {
				selectedKeys[i] = false;
			}
			return;
		}
		for (let i = 0; i < selectedKeys.length; i++) {
			selectedKeys[i] = true;
		}
	};

	const handleExport = async () => {
		const prepareKeys = keys.filter((key, index) => selectedKeys[index]);
		await core.exportKeys(prepareKeys);
	};
</script>

<Modal
	bind:open={$MPCKeysExportInterface.open}
	title="Export Cold Wallet Keys"
	kind="crystal"
	validate
	actionText="Export Keys"
	disabledAction={selectedKeys.length === 0 ? true : false}
	on:submit={handleExport}
>
	{#if keys.length}
		<div class="d-flex flex-column gap-1">
			<Label text="Set Your BBK Password" />
			<Input className="" required bind:value={$MPCKeysExportInterface.bbkPass} />
			<Note kind="danger" className="t-6 fs90 mb-4" text="Ensure your BBK password is secure, as it is required to decrypt your keys for future imports." />

			<div class="d-flex ai-c">
				<div>
					<h6 class="db w100 pb-0 mb-0 lh-sm">Keys Available To Export</h6>
					<span class="db w00 fs75 text-muted">Select keys to export</span>
				</div>
				{#if keys.length > 2}
					<Button
						kind="default"
						size="sm"
						text="{selectedKeys.filter((key) => key === true).length === selectedKeys.length ? 'Deselect' : 'Select'} All"
						className="ms-auto mb-2"
						onClick={handleSelectAll}
					/>
				{/if}
			</div>
			{#each keys as key, index}
				<Ticket selectable group={String(index)} value={selectedKeys[index]} bind:selected={selectedKeys[index]}>
					<div class="d-flex gap-2 ai-c jc-s">
						<SvgIcon icon="key" size={14} />
						<div class="d-flex flex-column">
							<span class="t-6">Unknown Wallet</span>
							<span class="fs80 text-muted">{key.key}</span>
						</div>
					</div>
				</Ticket>
			{/each}
		</div>
	{:else}
		<span class="t-6 fs110 text-center AlignCenter"> No keys available to export </span>
	{/if}
</Modal>
