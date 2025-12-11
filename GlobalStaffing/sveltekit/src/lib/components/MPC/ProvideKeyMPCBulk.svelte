<script lang="ts">
	import { onMount } from 'svelte';
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { device } from '$lib/services/utilities/general';
	import { Button, Dropzone, SvgIcon, ToggleButton } from '$lib/services/elements';
	import { MPCBulkInterface, MPCKeysImport, MPCBulkClass, MPCKeysImportMethodInterface, MPCKeysImportMethod, MPCSystemInterfaceReset } from './services';
	import { fly, fade } from 'svelte/transition';
	import { PendingApprovals } from '$lib/components/Approvals/services';
	import Checkbox from '$elements/Checkbox.svelte';
	import Modal from '$elements/Modal.svelte';
	import CanvasBlobBackground from '$lib/components/loaders/CanvasBlobBackground.svelte';
	export let open = false;

	const _MPCKeysImport = new MPCKeysImport();
	const _MPCBulkClass = new MPCBulkClass();
	export let allowProceed = false;

	$: allKeysProvided = false;
	$: {
		if ($MPCBulkInterface.signature.requiresDifferentMPCKeys) {
			allKeysProvided = Object.values($MPCBulkInterface.signature.requestsByWalletID).every((item) => item.length > 0 && item[0]._coldKeyAvailable);
		} else {
			if ($MPCKeysImportMethodInterface.mpcKeyByClip.trim().length > 0 && uploadMode === 1) {
				allowProceed = true;
			}
			if ($MPCKeysImportMethodInterface.mpcKeyByClip.trim() === '' && uploadMode === 1) {
				allowProceed = false;
			}
			allKeysProvided = allowProceed;
		}
	}

	$: droppedFile = '';

	onMount(() => {
		$MPCKeysImportMethodInterface.trustDevice = false;
	});

	const dropped = (e?) => {
		const keys = e ? (e?.acceptedFiles ?? []) : [$MPCKeysImportMethodInterface.mpcKeyByClip.trim()];
		if (e) {
			$MPCKeysImportMethodInterface.droppedFileEvent = e;
		} else {
			$MPCKeysImportMethodInterface.droppedFileEvent = undefined;
		}
		if (keys.length) {
			droppedFile = keys[0].file.path ?? 'BBK File';
			if (!$MPCBulkInterface.signature.requiresDifferentMPCKeys) {
				allowProceed = true;
			}
		}
	};

	const removeDroppedFile = () => {
		droppedFile = '';
		allowProceed = false;
		$MPCKeysImportMethodInterface.droppedFileEvent = undefined;
	};
	const handleImport = async (approveRun = true, item: ServerAPI.Transactions.processTransactionSignatureResponse) => {
		const keys = $MPCKeysImportMethodInterface.droppedFileEvent ? ($MPCKeysImportMethodInterface.droppedFileEvent.acceptedFiles ?? []) : [$MPCKeysImportMethodInterface.mpcKeyByClip.trim()];
		if (!keys.length) return;
		debugger;
		const imported = await _MPCKeysImport.importKeys({
			keys: keys,
			announceResult: false,
			seekKey: $MPCBulkInterface.signature.importSeekKey || item?.coldStorageID || provideKeyItem?.coldStorageID || '',
			importedByFile: $MPCKeysImportMethodInterface.droppedFileEvent ? true : false,
			storeKey: $MPCKeysImportMethodInterface.trustDevice,
			customerID: item?.customerID
		});
		if (imported?.imported && approveRun) {
			open = false;
			const _PendingApprovals = new PendingApprovals();
			await _PendingApprovals.approveBulk(true, imported);
		}
		// if (imported?.imported) {
		// if ($MPCBulkInterface.signature.signingRequestedByUser) {
		// 	const _Approvals = new Approvals();
		// 	open = false;
		// 	$MPCBulkInterface.signature.importKeyNeeded = open;
		// 	await _Approvals.approve(
		// 		true,
		// 		$MPCBulkInterface.signature.signingItem.transactionID,
		// 		$MPCBulkInterface.signature.signingItem.id,
		// 		eApprovalType.MPCSign,
		// 		$MPCKeysImportMethodInterface.trustDevice,
		// 		imported.keyPair
		// 	);
		// } else {
		// 	open = false;
		// 	handleCancel();
		// 	await $helloBar.open({ title: 'Key imported', type: 'success', open: true });
		// }
		// }
		return imported;
	};

	const handleCancel = async () => {
		await MPCSystemInterfaceReset();
	};

	const clearKeyDrop = () => {
		allowProceed = false;
		$MPCKeysImportMethodInterface.mpcKeyByClip = '';
		$MPCKeysImportMethodInterface.droppedFileEvent = undefined;
		droppedFile = '';
	};

	$: uploadMode = 0;

	$: provideKeyModal = false;
	$: provideKeyItem = undefined as ServerAPI.Transactions.processTransactionSignatureResponse | undefined;
	const provideKey = (item: ServerAPI.Transactions.processTransactionSignatureResponse) => {
		clearKeyDrop();
		provideKeyItem = item;
		provideKeyModal = true;
	};
	const handleProvideKey = async () => {
		if (!provideKeyItem) return;
		let imported = await handleImport(false, provideKeyItem);
		const importedKeyPair = imported?.keyPair;
		if (provideKeyItem && imported?.keyPair?.name?.includes(provideKeyItem.coldStorageID)) {
			await _MPCBulkClass.updateAvailableKeys(provideKeyItem, imported);
			provideKeyItem = undefined;
			provideKeyModal = false;
		}
	};

	const action = async () => {
		if (!$MPCBulkInterface.signature.requiresDifferentMPCKeys) {
			console.log('provideKeyItem', provideKeyItem);
			if (!provideKeyItem) {
				provideKeyItem = $MPCBulkInterface.signature.signingItems[0];
			}
			await handleImport(true, provideKeyItem);
		} else {
			open = false;
			const _PendingApprovals = new PendingApprovals();
			await _PendingApprovals.approveBulk(true);
		}
	};
</script>

{#if open}
	<div
		transition:fade={{ duration: 100 }}
		class="mpcgenloader bg-blur floating fixed flex flex-col items-center justify-center gap-1"
		class:multipleSign={$MPCBulkInterface.signature.requiresDifferentMPCKeys}
	>
		<div transition:fly={{ y: 100, duration: 500 }} class="keyimported b-r z3 shadow-ticket relative flex flex-col items-center justify-start gap-1 overflow-hidden">
			<div id="bulkInterfaceInr" class="b-r z3 !w-full relative flex flex-col items-center justify-center gap-1 overflow-hidden p-4">
				<h6 class="fs130 mt-2 mb-3">Bulk Sign With Your Private Key{$MPCBulkInterface.signature.requiresDifferentMPCKeys ? 's' : ''}</h6>

				{#if $MPCBulkInterface.signature.requiresDifferentMPCKeys}
					<div class="!w-full flex flex-col gap-1">
						{#if $MPCBulkInterface.signature.requestsByWalletID}
							{#key $MPCBulkInterface.signature.requestsByWalletID}
								{#each Object.keys($MPCBulkInterface.signature.requestsByWalletID) as key}
									{#if $MPCBulkInterface.signature.requestsByWalletID?.[key]?.[0]}
										<div class="bg-blur !w-full b-r fs90 flex items-center justify-between gap-2 p-2">
											<div class="flex items-center justify-center gap-1">
												<SvgIcon icon="outline/key" className="text-{$MPCBulkInterface.signature.requestsByWalletID[key][0]._coldKeyAvailable ? 'success' : 'danger'}" size={12} />
												<span style="user-select:all;">{$MPCBulkInterface.signature.requestsByWalletID[key][0].accountID}-{$MPCBulkInterface.signature.requestsByWalletID[key][0].accountName}</span>
											</div>
											<div class="flex items-center justify-center gap-1">
												{#if $MPCBulkInterface.signature.requestsByWalletID[key][0]._coldKeyAvailable}
													<span class="t-6 lh-1 fs90 text-success flex items-center justify-center gap-1" style:height="var(--control-size-xs)">
														<SvgIcon icon="check" size={12} />
														Key Provided
													</span>
												{:else}
													<Button
														text="Provide Key"
														icon="outline/key"
														iconSize={10}
														kind="default"
														size="xs"
														className="self-center"
														onClick={() => provideKey($MPCBulkInterface.signature.requestsByWalletID[key][0])}
													/>
												{/if}
											</div>
										</div>
									{/if}
								{/each}
							{/key}
						{/if}
					</div>
				{:else}
					{#if $MPCBulkInterface.signature.signingItems[0] && $MPCBulkInterface.signature.signingItems[0]._accountID > 0}
						<span class="t-4 fs80">Required Key Identifier</span>
						<span class="t-6 fs90 db mb-3" style="max-width:250px; break-word:break-all;"
							>{$MPCBulkInterface.signature.signingItems[0]._accountID}-{$MPCBulkInterface.signature.signingItems[0]._accountName}</span
						>
					{/if}
					<ToggleButton
						className="!w-full"
						size={$device.desktop ? 'sm' : 'lg'}
						nav
						items={[
							{ text: 'BBK File', value: 0, icon: 'outline/file-upload', size: $device.desktop ? 14 : 20 },
							{ text: 'Clipboard', value: 1, icon: 'clipboard', size: $device.desktop ? 14 : 20 }
						]}
						bind:selectedValue={uploadMode}
						on:select={clearKeyDrop}
					/>

					{#if uploadMode == 0}
						<div class="relative mb-3">
							<Dropzone accept=".bbk" customDropzone optimizeImage={false} showUploadManager={false} on:accept={(e) => dropped(e.detail)}>
								{#if droppedFile}
									<span class="dropfilebox t-6 mt-3 flex flex-col items-center justify-center p-3 text-center">Provided key: {droppedFile} <span class="fs80">You may proceed</span></span>
								{:else}
									<span class="dropfilebox t-6 mt-3 flex flex-col items-center justify-center gap-6 p-3 text-center">
										<SvgIcon icon="outline/file-upload" size={30} />
										Drop your BBK file here to proceed
									</span>
								{/if}
								<input type="file" class="hidden" id="file" name="file" accept=".bbk" />
							</Dropzone>
							{#if droppedFile}
								<span class="fs90 db t-6 !w-full absolute flex items-center justify-center text-center" style="top:100%; z-index:3; width:100%; padding-top:5px;" on:click={removeDroppedFile}
									><SvgIcon icon="trash-o" size={14} className="svg-danger me-1" /> Remove provided key</span
								>
							{/if}
						</div>
					{:else if !droppedFile}
						<div class="!w-full mt-1 flex flex-col items-center">
							<div class="mpcbyclip !w-full mt-3 flex flex-col gap-1">
								<textarea class="form-control !w-full" placeholder="Paste your private key..." bind:value={$MPCKeysImportMethodInterface.mpcKeyByClip}></textarea>
							</div>
						</div>
					{/if}
				{/if}
				<div class="!w-full mt-3 flex flex-col items-center gap-2 text-center">
					{#if $MPCBulkInterface.signature.signingItems.length > 0}
						<span class="fs90 lh-sm text-ceenter db mb-2" style="max-width:250px;">You will bulk sign <span class="t-6">{$MPCBulkInterface.signature.signingItems.length} transactions.</span></span>
					{/if}

					<Button kind="primary" disabled={!allowProceed && !allKeysProvided} text="Bulk Sign" size="lg" className="!w-full" onClick={() => action()} />
					<Button text="Cancel" kind="default" size="xs" className="self-center" onClick={handleCancel} />
				</div>
			</div>
			<!-- <CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={5} speed="30s" /> -->
			<CanvasBlobBackground blur={4} className="absolute top-0 left-0 !w-full !h-full z1" width="100%" height="100%" opacity={0.3} />
		</div>
	</div>
{/if}

<Modal bind:open={provideKeyModal} kind="message" singleAction={false} modalClass="z1000" actionText="Provide Key" width={400} on:submit={() => handleProvideKey()} closeButtonText="Close">
	{#if provideKeyItem}
		<div class="flex flex-col items-center gap-2 text-center">
			{#if provideKeyItem.accountID > 0}
				<span class="t-4 fs100 lh-1 t-6">Required Key Identifier</span>
				<span class="t-6 fs90 db lh-sm mb-2" style="max-width:250px; break-word:break-all;">{provideKeyItem.accountID}-{provideKeyItem.accountName}</span>
			{/if}
			<ToggleButton
				className="!w-full"
				size={$device.desktop ? 'sm' : 'lg'}
				nav
				items={[
					{ text: 'BBK File', value: 0, icon: 'outline/file-upload', size: $device.desktop ? 14 : 20 },
					{ text: 'Clipboard', value: 1, icon: 'clipboard', size: $device.desktop ? 14 : 20 }
				]}
				bind:selectedValue={uploadMode}
				on:select={clearKeyDrop}
			/>

			{#if uploadMode == 0}
				<div class="relative mb-3">
					<Dropzone accept=".bbk" customDropzone optimizeImage={false} showUploadManager={false} on:accept={(e) => dropped(e.detail)}>
						{#if droppedFile}
							<span class="dropfilebox t-6 mt-3 flex flex-col items-center justify-center p-3 text-center">Provided key: {droppedFile} <span class="fs80">You may proceed</span></span>
						{:else}
							<span class="dropfilebox t-6 mt-3 flex flex-col items-center justify-center gap-6 p-3 text-center">
								<SvgIcon icon="outline/file-upload" size={30} />
								Drop your BBK file here to proceed
							</span>
						{/if}
						<input type="file" class="hidden" id="file" name="file" accept=".bbk" />
					</Dropzone>
					{#if droppedFile}
						<span class="fs90 db t-6 !w-full absolute flex items-center justify-center text-center" style="top:100%; z-index:3; width:100%; padding-top:5px;" on:click={removeDroppedFile}
							><SvgIcon icon="trash-o" size={14} className="svg-danger me-1" /> Remove provided key</span
						>
					{/if}
				</div>
			{:else if !droppedFile}
				<div class="!w-full mt-1 flex flex-col items-center">
					<div class="mpcbyclip !w-full mt-3 flex flex-col gap-1">
						<textarea class="form-control !w-full" placeholder="Paste your private key..." bind:value={$MPCKeysImportMethodInterface.mpcKeyByClip}></textarea>
					</div>
				</div>
			{/if}

			<div class="!w-full mt-2 flex flex-col items-center gap-1">
				<Checkbox bind:checked={$MPCKeysImportMethodInterface.trustDevice} on:checked={() => console.log('checked')} size="sm" className="fs100" labelClass="lh-sm" text="Trust this device?" />
				<span class="fs80 lh-sm text-ceenter db mb-2" style="max-width:230px;">If trusted, we will store this key on this device for faster future access.</span>
			</div>
		</div>
	{/if}
	<div slot="background">
		<CanvasBlobBackground blur={4} className="absolute top-0 left-0 !w-full !h-full" width="100%" height="100%" opacity={0.2} />
	</div>
</Modal>

<style>
	.multipleSign .keyimported {
		width: 100%;
		max-width: 440px;
	}

	textarea {
		height: 200px;
		max-height: 200px;
		min-height: 200px;
		max-width: 300px;
		min-width: 300px;
		width: 100%;
		font-size: 12px;
		padding: 15px;
		background: var(--bg-frame);

		color: var(--bba-primary);
	}
	.dropfilebox,
	.mpcbyclip {
		height: 200px;
		max-height: 200px;
		min-height: 200px;
		max-width: 300px;
		min-width: 300px;
		width: 100%;
		border-radius: 10px;
		font-size: 14px;
		color: var(--bba-primary);

		background: var(--bg-frame);
	}

	.dropfilebox {
		border: 2px dashed var(--bba-primary);
	}
	/* desktop only media */
	@media (min-width: 992px) {
		:global(.dropfilebox:hover) {
			opacity: 1;
		}
	}

	@media (max-width: 992px) {
		.dropfilebox,
		.mpcbyclip,
		textarea {
			height: 300px;
			max-height: 300px;
			min-height: 300px;
			max-width: 90%;
			min-width: 320px;
			width: 100%;
			border-radius: 10px;
			font-size: 14px;
			color: var(--bba-primary);

			background: var(--bg-frame);
		}
	}

	:global(.mpcgenloader.floating:before) {
		position: absolute;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		width: 100%;
		height: 100%;
		content: '';
		opacity: 0.1;
		background: linear-gradient(10deg, #f79533, #003cff, #00bbff, #a166ab, #5073b8, #5100ff, #07b39b, #6fba82);

		animation: animatedgradient 6s ease alternate infinite;
		-webkit-animation: animatedgradient 6s ease alternate infinite;
		background-size: 300% 300%;
	}
</style>
