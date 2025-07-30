<!-- <script context="module">
	import { MPCKeysImportMethodInterface as mpcinterface } from './services';
	import { get } from 'svelte/store';
	export const importKey = async () => {
		const _MPCKeysImportMethodInterface = get(mpcinterface);
		const _MPCKeysImport = new MPCKeysImport();
		const keys = _MPCKeysImportMethodInterface.droppedFileEvent ? (_MPCKeysImportMethodInterface.droppedFileEvent.acceptedFiles ?? []) : [_MPCKeysImportMethodInterface.mpcKeyByClip.trim()];
		if (!keys.length) return;
		const imported = await _MPCKeysImport.importKeys(keys, false, '', _MPCKeysImportMethodInterface.droppedFileEvent ? true : false, _MPCKeysImportMethodInterface.trustDevice);
		return imported;
	};
</script> -->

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

	export let open = false;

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
		// if ($MPCSystemInterface.signature.signingRequestedByUser) {
		// 	// not signingRequestedByUser means user is importing key on his own from accounts area
		// 	$MPCKeysImportMethodInterface.trustDevice = false;
		// }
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
	const handleImport = async () => {
		const keys = $MPCKeysImportMethodInterface.droppedFileEvent ? ($MPCKeysImportMethodInterface.droppedFileEvent.acceptedFiles ?? []) : [$MPCKeysImportMethodInterface.mpcKeyByClip.trim()];
		if (!keys.length) return;
		debugger;
		const imported = await _MPCKeysImport.importKeys(
			keys,
			false,
			$MPCSystemInterface.signature.importSeekKey,
			$MPCKeysImportMethodInterface.droppedFileEvent ? true : false,
			$MPCKeysImportMethodInterface.trustDevice
		);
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
					keyPair: imported.keyPair
				});
			} else {
				open = false;
				handleCancel();
				await $helloBar.open({ title: 'Key imported', type: 'success', open: true });
			}
		}
	};

	const handleCancel = () => {
		$MPCSystemInterface = new MPCInterface();
		$MPCKeysImportMethodInterface = new MPCKeysImportMethod();
		signingInProgress = false;
	};

	const handleSign = async (accountID: number) => {
		// const key = await importKey();
		// if (!key) return await signFailedMessage();
		// // const _DownloadMPCKeyInterface = get(DownloadMPCKeyInterface);
		// // const account = _DownloadMPCKeyInterface.account?.account ?? undefined;
		// const accounts = await getAccounts();
		// const account = accounts.find((a) => a.id === accountID) ?? undefined;
		// if (!account) return await _recurringModals.hellobar_error({ open: true, type: 'error', title: 'Issue verifying signature, please try again' });
		// const mpcKeyValidation = new MPCKeyValidation();
		// const message = await mpcKeyValidation.mpcKeyValidationGetMessage(account.address ?? '');
		// const start = await mpcKeyValidation.mpcKeyValidationStartSigning(message, key);
		// if (!start || !message) return await signFailedMessage();
		// if (Array.isArray(start) && !start[0]?.r) {
		// 	return await signFailedMessage();
		// }
		// const finish = await mpcKeyValidation.mpcKeyValidationFinishSigning(start, message, account);
		// if (finish) {
		// 	await _recurringModals.hellobar_success({ open: true, type: 'success', title: 'Signature verified. Your new MPC wallet has been added to your account.' });
		// 	handleClose();
		// } else {
		// 	await signFailedMessage();
		// }
		// return finish;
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
	<div transition:fade={{ duration: 100 }} class="mpcgenloader d-flex ai-c jc-c flex-column gap-1 p-r ns bg-blur floating">
		{#if signingInProgress}
			<div class="d-flex ai-c jc-c flex-column gap-1 position-absolute w100 h100" style=" z-index:5; top:0; left:0; right:0; bottom:0; background:rgba(255,255,255,0.2); backdrop-filter:blur(40px);">
				<CubeLoader />
				<h6 class="mt-2 fs90 t-6">Verifying Your Signature <AnimatedDots /></h6>

				<!-- <Button text="Cancel" kind="default" size="xs" className="position-absolute" onClick={handleCancel} style="bottom:38px;" /> -->
			</div>
		{/if}

		<div
			transition:fly={{ y: 100, duration: 500 }}
			class:disabled={signingInProgress}
			class="keyimported d-flex ai-c jc-s flex-column gap-1 b-r z3 overflow-hidden bg-blur overflow-hidden position-relative shadow-ticket"
		>
			<div class="d-flex ai-c jc-c flex-column gap-1 b-r z3 c-p bg-blur overflow-hidden position-relative p-4">
				<h6 class="mt-2 mb-3 fs130">Sign With Your Private Key</h6>

				{#if $MPCSystemInterface.signature.signingItem?._accountID > 0}
					<span class="t-4 fs80">Required Key Identifier</span>
					<span class="t-6 fs90 db mb-3" style="max-width:250px; break-word:break-all;"
						>{$MPCSystemInterface.signature.signingItem._accountID}-{$MPCSystemInterface.signature.signingItem._accountName}</span
					>
				{/if}
				<ToggleButton
					className="w100"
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
					<div class="position-relative mb-3">
						<Dropzone accept=".bbk" customDropzone optimizeImage={false} showUploadManager={false} on:accept={(e) => dropped(e.detail)}>
							{#if droppedFile}
								<span class="d-flex flex-column p-3 dropfilebox text-center t-6 mt-3 ai-c jc-c">Provided key: {droppedFile} <span class="fs80">You may proceed</span></span>
							{:else}
								<span class="d-flex flex-column gap-3 p-3 dropfilebox text-center t-6 mt-3 ai-c jc-c">
									<SvgIcon icon="outline/file-upload" size={30} />
									Drop your BBK file here to proceed
								</span>
							{/if}
							<input type="file" class="d-none" id="file" name="file" accept=".bbk" />
						</Dropzone>
						{#if droppedFile}
							<span class="fs90 db t-6 position-absolute w100 text-center d-flex ai-c jc-c" style="top:100%; z-index:3; width:100%; padding-top:5px;" on:click={removeDroppedFile}
								><SvgIcon icon="trash-o" size={14} className="svg-danger me-1" /> Remove provided key</span
							>
						{/if}
					</div>
				{:else if !droppedFile}
					<div class="d-flex flex-column ai-c w100 mt-1">
						<div class="mpcbyclip w100 d-flex flex-column gap-1 mt-3">
							<textarea class="form-control w100" placeholder="Paste your private key..." bind:value={$MPCKeysImportMethodInterface.mpcKeyByClip}></textarea>
						</div>
					</div>
				{/if}

				<div class="mt-3 w100 d-flex flex-column gap-2 ai-c text-center">
					{#if $MPCSystemInterface.signature.signingRequestedByUser}
						<Checkbox bind:checked={$MPCKeysImportMethodInterface.trustDevice} on:checked={() => console.log('checked')} size="sm" className="fs100" labelClass="lh-sm" text="Trust this device?" />
						<span class="fs80 lh-sm text-ceenter mb-2 db" style="max-width:230px;">If trusted, we will store your key on this device for faster future access.</span>
					{/if}
					<Button kind="primary" disabled={!allowProceed} text={$MPCSystemInterface.signature.signingRequestedByUser ? 'Proceed' : 'Sign'} size="lg" className="w100" onClick={() => handleImport()} />
					<Button text="Cancel" kind="default" size="xs" className="align-self-center" onClick={handleCancel} />
				</div>
			</div>

			<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={5} speed="30s" />
		</div>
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
		background: rgba(255, 255, 255, 0.8);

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

		background: rgba(255, 255, 255, 0.8);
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

			background: rgba(255, 255, 255, 0.8);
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
