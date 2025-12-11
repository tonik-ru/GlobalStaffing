<script context="module">
	import { MPCKeysImportMethodInterface as mpcinterface } from './services';
	import { get } from 'svelte/store';
	export const importKey = async () => {
		const _MPCKeysImportMethodInterface = get(mpcinterface);
		const _MPCKeysImport = new MPCKeysImport();
		const keys = _MPCKeysImportMethodInterface.droppedFileEvent ? (_MPCKeysImportMethodInterface.droppedFileEvent.acceptedFiles ?? []) : [_MPCKeysImportMethodInterface.mpcKeyByClip.trim()];
		if (!keys.length) return;
		const imported = await _MPCKeysImport.importKeys({
			keys,
			announceResult: false,
			seekKey: '',
			importedByFile: _MPCKeysImportMethodInterface.droppedFileEvent ? true : false,
			storeKey: _MPCKeysImportMethodInterface.trustDevice
		});
		return imported;
	};
</script>

<script lang="ts">
	import { onMount } from 'svelte';
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import AnimatedDots from '$lib/components/elements/AnimatedDots.svelte';
	import { device } from '$lib/services/utilities/general';
	import Button from '$elements/Button.svelte';
	import Dropzone from '$elements/Dropzone.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Checkbox from '$elements/Checkbox.svelte';
	import ToggleButton from '$elements/ToggleButton.svelte';
	import { MPCSystemInterface, MPCKeysImport, MPCInterface, MPCKeysImportMethodInterface, MPCKeysImportMethod } from './services';
	import { fly, fade } from 'svelte/transition';
	import { Approvals } from '$lib/components/Header/services';
	import { eApprovalType } from '$lib/services/misc/types';
	import { helloBar } from '../elements/services';
	import { cancelMPCSignature } from '$components/Transactions/services';

	export let open = false;
	export let modal = true;

	const _MPCKeysImport = new MPCKeysImport();
	export let allowProceed = false;
	$: droppedFile = '';
	$: if ($MPCKeysImportMethodInterface.mpcKeyByClip.trim().length > 0 && uploadMode === 1) {
		allowProceed = true;
	}
	$: if ($MPCKeysImportMethodInterface.mpcKeyByClip.trim() === '' && uploadMode === 1) {
		allowProceed = false;
	}
	$: signingInProgress = $MPCSystemInterface?.signature?.signingInProgress ?? false;

	onMount(() => {
		if ($MPCSystemInterface.signature.signingRequestedByUser) {
			// not signingRequestedByUser means user is importing key on his own from accounts area
			$MPCKeysImportMethodInterface.trustDevice = false;
		}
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
			allowProceed = true;
		}
	};

	const removeDroppedFile = () => {
		droppedFile = '';
		allowProceed = false;
		$MPCKeysImportMethodInterface.droppedFileEvent = undefined;
	};
	const handleImport = async (signingItem: ServerAPI.Transactions.processTransactionSignatureResponse) => {
		const keys = $MPCKeysImportMethodInterface.droppedFileEvent ? ($MPCKeysImportMethodInterface.droppedFileEvent.acceptedFiles ?? []) : [$MPCKeysImportMethodInterface.mpcKeyByClip.trim()];
		if (!keys.length) return;
		const imported = await _MPCKeysImport.importKeys({
			keys: keys,
			announceResult: false,
			seekKey: $MPCSystemInterface.signature.importSeekKey,
			importedByFile: $MPCKeysImportMethodInterface.droppedFileEvent ? true : false,
			storeKey: $MPCKeysImportMethodInterface.trustDevice,
			customerID: signingItem.customerID || $MPCSystemInterface.signature.signingItem?.customerID || undefined
		});
		if (imported?.imported) {
			if ($MPCSystemInterface.signature.signingRequestedByUser) {
				const _Approvals = new Approvals();
				open = false;
				$MPCSystemInterface.signature.importKeyNeeded = open;
				await _Approvals.approve({
					approve: true,
					transactionID: $MPCSystemInterface.signature.signingItem.transactionID,
					approveID: $MPCSystemInterface.signature.signingItem.id,
					action: eApprovalType.MPCSign,
					userTriggered: true,
					trustDevice: $MPCKeysImportMethodInterface.trustDevice,
					keyPair: imported.keyPair,
					approveObject: $MPCSystemInterface.signature.signingItem
				});
			} else {
				open = false;
				handleCancel();
				await $helloBar.open({ title: 'Key imported', type: 'success', open: true });
			}
		}
	};

	const handleCancel = async () => {
		if ($MPCSystemInterface.signature.signingItem.transactionID) {
			await cancelMPCSignature($MPCSystemInterface.signature.signingItem.transactionID, false);
		}
		$MPCSystemInterface = new MPCInterface();
		$MPCKeysImportMethodInterface = new MPCKeysImportMethod();
		signingInProgress = false;
	};

	const clearKeyDrop = () => {
		allowProceed = false;
		$MPCKeysImportMethodInterface.mpcKeyByClip = '';
		$MPCKeysImportMethodInterface.droppedFileEvent = undefined;
		droppedFile = '';
	};

	$: uploadMode = 0;
</script>

{#if open}
	<div transition:fade={{ duration: 100 }} class={modal ? 'mpcgenloader ns bg-blur floating fixed flex flex-col items-center justify-center gap-1' : '!h-full flex flex-col pt-3'}>
		{#if signingInProgress}
			<div
				class="!w-full !h-full absolute flex flex-col items-center justify-center gap-1"
				style=" z-index:5; top:0; left:0; right:0; bottom:0; background:rgba(255,255,255,0.2); backdrop-filter:blur(40px);"
			>
				<CubeLoader />
				<h6 class="fs90 t-6 mt-2">Verifying Your Signature <AnimatedDots /></h6>

				<!-- <Button text="Cancel" kind="default" size="xs" className="absolute" onClick={handleCancel} style="bottom:38px;" /> -->
			</div>
		{/if}

		<div
			transition:fly={{ y: 100, duration: 500 }}
			class:disabled={signingInProgress}
			class="keyimported b-r z3 flex flex-col items-center justify-start gap-1 overflow-hidden {modal ? 'bg-blur shadow-ticket relative overflow-hidden' : 'flex-1 bg-transparent pb-4'}"
		>
			<div class="b-r z3 c-p flex flex-col items-center justify-center gap-1 {modal ? 'bg-blur relative overflow-hidden p-4' : ''}">
				{#if modal}
					<h6 class="fs130 mt-2 mb-3">Sign With Your Private Key</h6>
				{/if}
				{#if $MPCSystemInterface.signature.signingItem?._accountID > 0}
					<span class="t-4 fs80">Required Key Identifier</span>
					<span class="t-6 fs90 db mb-3" style="max-width:250px; break-word:break-all;"
						>{$MPCSystemInterface.signature.signingItem._accountID}-{$MPCSystemInterface.signature.signingItem._accountName}</span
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
					<div class="relative" class:mb-3={modal}>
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
				{#if modal}
					<div class="!w-full mt-3 flex flex-col items-center gap-2 text-center">
						{#if $MPCSystemInterface.signature.signingRequestedByUser}
							<Checkbox bind:checked={$MPCKeysImportMethodInterface.trustDevice} on:checked={() => console.log('checked')} size="sm" className="fs100" labelClass="lh-sm" text="Trust this device?" />
							<span class="fs80 lh-sm text-ceenter db mb-2" style="max-width:230px;">If trusted, we will store your key on this device for faster future access.</span>
						{/if}
						{#if $MPCSystemInterface.signature.signingItem}
							<Button
								kind="primary"
								disabled={!allowProceed}
								text={$MPCSystemInterface.signature.signingRequestedByUser ? 'Proceed' : 'Sign'}
								size="lg"
								className="!w-full"
								onClick={() => handleImport($MPCSystemInterface.signature.signingItem)}
							/>
						{/if}
						<Button text="Cancel" kind="default" size="xs" className="self-center" onClick={handleCancel} />
					</div>
				{/if}
			</div>
			{#if modal}
				<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={5} speed="30s" />
			{/if}
		</div>
		{#if !modal}
			<div class="mt-4 flex flex-col items-center justify-center gap-2 text-center">
				<Checkbox bind:checked={$MPCKeysImportMethodInterface.trustDevice} on:checked={() => console.log('checked')} size="sm" className="fs100" labelClass="lh-sm" text="Trust this device?" />
				<span class="fs80 lh-sm text-ceenter db mb-2" style="max-width:230px;">If trusted, we will store your key on this device for faster future access.</span>
			</div>
		{/if}
	</div>
{/if}

<style>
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
