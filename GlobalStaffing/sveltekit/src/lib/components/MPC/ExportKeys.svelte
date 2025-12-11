<script lang="ts">
	import { Modal, Ticket, SvgIcon, Button, Input, Label, Note } from '$lib/services/elements';
	import { MPCKeysExportInterface, MPCKeysGetAllStored, MPCKeysExport } from './services';
	import { AesEncryptor } from '$lib/services/mpcWallet/services/aesEncryptor';
	import { generateAndDownloadTXT } from '$lib/services/utilities/general';
	import { accountInformation } from '$lib/services/utilities/stores';
	import Storage from '$lib/services/utilities/storage';
	import { onMount } from 'svelte';
	import { arrayBufferToBase64 } from '$lib/services/utilities/converter';
	import { accounts } from '$lib/services/utilities/stores';

	const storage = new Storage();
	const core = new MPCKeysExport();

	let keys: Storage.LocalStorage[] = [];
	$: selectedKeys = [] as any[];
	$: accountsName = [] as any[];
	$: accountsAddress = [] as any[];
	onMount(async () => {
		keys = await MPCKeysGetAllStored();
		const parsedKeys: Storage.LocalStorage[] = [];
		for (let i in keys) {
			const a = $accounts.find((acc) => acc.coldStorageID === keys[Number(i)].key.replace(/partyKeys-\d+-/, ''));
			if (!a) {
				// remove from array by index
				continue;
			}
			parsedKeys.push(keys[Number(i)]);
			accountsName.push(a.displayNameDashboard);
			accountsAddress.push(a.address);
			selectedKeys.push(false);
		}
		keys = parsedKeys;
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
		<div class="flex flex-col gap-1">
			<!-- <Label text="Set Your BBK Password" />
			<Input className="" required bind:value={$MPCKeysExportInterface.bbkPass} />
			<Note kind="danger" className="t-6 fs90 mb-4" text="Ensure your BBK password is secure, as it is required to decrypt your keys for future imports." /> -->

			<div class="flex items-center">
				<div>
					<h6 class="db !w-full lh-sm mb-0 pb-0">Keys Available To Export</h6>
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
					<div class="flex items-center justify-start gap-2">
						<span class="bg-default br-100 db flex items-center justify-center" style="width:35px; height:35px;">
							<SvgIcon icon="key" size={14} />
						</span>
						<div class="flex flex-col">
							<span class="t-6 lh-1">{accountsName[index] ?? 'Unknown Wallet'}</span>
							<span class="fs80 text-muted">{accountsAddress[index] ?? 'Unknown Address'}</span>
							<span class="fs75 text-muted">{key.key}</span>
						</div>
					</div>
				</Ticket>
			{/each}
		</div>
	{:else}
		<span class="t-6 fs110 AlignCenter text-center"> No keys available to export </span>
	{/if}
</Modal>
