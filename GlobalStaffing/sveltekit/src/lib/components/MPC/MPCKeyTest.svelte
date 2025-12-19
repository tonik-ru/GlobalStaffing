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
	import { MPCSystemInterface, MPCKeysImport, MPCInterface, MPCKeysImportMethodInterface, MPCKeysImportMethod, MPCKeyValidationStore, MPCSystemInterfaceReset } from './services';
	import { fly, fade } from 'svelte/transition';
	import { Approvals } from '$lib/components/Header/services';
	import { eApprovalType } from '$lib/services/misc/types';
	import CanvasBlobBackground from '$lib/components/loaders/CanvasBlobBackground.svelte';
	import { helloBar } from '../elements/services';

	export let open = false;
	export let allowProceed = false;

	$: droppedFile = '';
	$: if ($MPCKeyValidationStore.mpcKeyByClip.trim().length > 0 && uploadMode === 1) {
		allowProceed = true;
	}
	$: if ($MPCKeyValidationStore.mpcKeyByClip.trim() === '' && uploadMode === 1) {
		allowProceed = false;
	}
	$: signingInProgress = $MPCKeyValidationStore?.signingInProgress ?? false;
	$: uploadMode = 0;
	$: trustDevice = false;

	let mpcKeyElement: HTMLDivElement;
	onMount(() => {
		setMinDimensions(mpcKeyElement);
	});

	const dropped = (e?) => {
		const keys = e ? (e?.acceptedFiles ?? []) : [$MPCKeyValidationStore.mpcKeyByClip.trim()];
		if (e) {
			$MPCKeyValidationStore.droppedFileEvent = e;
		} else {
			$MPCKeyValidationStore.droppedFileEvent = undefined;
		}
		if (keys.length) {
			droppedFile = keys[0].file.path ?? 'BBK File';
			allowProceed = true;
		}
	};
	const removeDroppedFile = () => {
		droppedFile = '';
		allowProceed = false;
		$MPCKeyValidationStore.droppedFileEvent = undefined;
	};
	const handleImport = async () => {
		const keys = $MPCKeyValidationStore.droppedFileEvent ? ($MPCKeyValidationStore.droppedFileEvent.acceptedFiles ?? []) : [$MPCKeyValidationStore.mpcKeyByClip.trim()];
		if (!keys.length) return;
		await $MPCKeyValidationStore.init($MPCKeyValidationStore.account, keys, trustDevice);
	};

	const handleCancel = async () => {
		await $MPCKeyValidationStore.reset(true);
	};

	const handleBack = async () => {
		await $MPCKeyValidationStore.reset(false, $MPCKeyValidationStore.account);
	};
	const clearKeyDrop = () => {
		allowProceed = false;
		$MPCKeyValidationStore.mpcKeyByClip = '';
		$MPCKeyValidationStore.droppedFileEvent = undefined;
		droppedFile = '';
	};

	const setMinDimensions = (node) => {
		if (!node) return;
		node.style.minWidth = $device.desktop ? node.clientWidth + 'px' : '90%';
		node.style.minHeight = $device.desktop ? node.clientHeight + 'px' : '90%';
	};
</script>

{#if open}
	<div
		transition:fade={{ duration: 100 }}
		class="mpcgenloader ns bg-blur floating fixed flex flex-col items-center justify-center gap-1"
		class:desktop={$device.desktop}
		class:mobile={!$device.desktop}
		style="z-index:9 !important;"
	>
		<!-- {#if signingInProgress}
			<div class="flex items-center justify-center flex-col gap-1 absolute w-full! !h-full" style=" z-index:5; top:0; left:0; right:0; bottom:0; background:rgba(255,255,255,0.2); backdrop-filter:blur(40px);">
				<CubeLoader />
				<h6 class="mt-2 fs90 t-6">Validating Your MPC Key <AnimatedDots /></h6>
			</div>
		{/if} -->

		<div
			transition:fly={{ y: 100, duration: 500 }}
			class:disabled={signingInProgress}
			class="keyimported b-r z3 bg-blur shadow-ticket relative flex flex-col items-center justify-start gap-1 overflow-hidden"
			bind:this={mpcKeyElement}
			use:setMinDimensions
		>
			<div
				class="mpcKeyTestEl b-r z3 c-p w-full! !h-full relative flex flex-col items-center justify-center gap-1 overflow-hidden p-4"
				class:finished={$MPCKeyValidationStore.keyValidationFinished}
				class:success={$MPCKeyValidationStore.keyValidationSuccess}
				class:failed={!$MPCKeyValidationStore.keyValidationSuccess}
				style="min-width:300px; min-height:300px;"
			>
				{#if $MPCKeyValidationStore.keyValidationFinished}
					<div class="flex !h-full w-full! flex-col items-center justify-center">
						{#if $MPCKeyValidationStore.keyValidationSuccess}
							<div class="flex !h-full flex-col items-center justify-center gap-6 self-center justify-self-center">
								<div class="bg-success rounded-circle">
									<SvgIcon icon="nopack/animated-success.svg" size={80} />
								</div>
								<div class="lh-sm flex flex-col gap-1">
									<span class="fs90 t-5 text-center">{$MPCKeyValidationStore.account.name}</span>
									<span class="fs80 t-5 flex items-center justify-center gap-1 text-center"
										><SvgIcon icon="key" className="" size={10} /> {$MPCKeyValidationStore.account.id}-{$MPCKeyValidationStore.account.name}</span
									>
									<span class="fs90 t-5 lh-md mt-3 mb-2 text-center">MPC key validation was successful.<br />You can now close this window.</span>
								</div>
							</div>
							<div class="w-full! mt-auto flex flex-col items-center gap-2 text-center">
								<Button text="OK" kind="primary" size="lg" className="self-center w-full!" onClick={handleCancel} />
							</div>
						{:else}
							<div class="flex !h-full flex-col items-center justify-center gap-6 self-center justify-self-center">
								<div class=" rounded-circle">
									<SvgIcon icon="nopack/animated-warning.svg" size={100} />
								</div>
								<div class="lh-sm flex flex-col gap-1">
									<span class="fs90 t-5 text-center">{$MPCKeyValidationStore.account.name}</span>
									<span class="fs80 t-5 flex items-center justify-center gap-1 text-center"
										><SvgIcon icon="key" className="" size={10} /> {$MPCKeyValidationStore.account.id}-{$MPCKeyValidationStore.account.name}</span
									>
									<span class="fs90 t-5 lh-md mt-3 mb-2 text-center">MPC key validation failed.<br />Please try a different key.</span>
								</div>
							</div>
							<div class=" w-full! mt-auto flex flex-col items-center justify-end gap-2 text-center">
								<Button text="Try a Different Key" kind="primary" size="lg" className=" w-full!" onClick={handleBack} />
								<Button text="Cancel" kind="default" size="xs" className="self-center" onClick={handleCancel} />
							</div>
						{/if}
					</div>
				{:else}
					<h6 class="fs130 mt-2 mb-3">MPC Key Validation</h6>

					<span class="t-4 fs80">Required Key Identifier</span>
					<span class="t-6 fs90 db mb-3" style="max-width:250px; break-word:break-all;">{$MPCKeyValidationStore.account.id}-{$MPCKeyValidationStore.account.name}</span>
					<ToggleButton
						className="w-full!"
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
						<div class="relative mb-4">
							<Dropzone accept=".bbk" customDropzone optimizeImage={false} showUploadManager={false} on:accept={(e) => dropped(e.detail)}>
								{#if droppedFile}
									<span class="dropfilebox t-6 mt-3 flex flex-col items-center justify-center p-3 text-center">Provided key: {droppedFile} <span class="fs80">You may proceed</span></span>
								{:else}
									<span class="dropfilebox t-6 mt-3 flex flex-col items-center justify-center gap-6 p-3 text-center">
										<SvgIcon icon="outline/file-upload" size={30} />
										Drop your BBK file here to validate
									</span>
								{/if}
								<input type="file" class="hidden" id="file" name="file" accept=".bbk" />
							</Dropzone>
							{#if droppedFile}
								<span class="fs90 db t-6 w-full! absolute flex items-center justify-center text-center" style="top:100%; z-index:3; width:100%; padding-top:5px;" on:click={removeDroppedFile}
									><SvgIcon icon="trash-o" size={14} className="svg-danger me-1" /> Remove provided key</span
								>
							{/if}
						</div>
					{:else if !droppedFile}
						<div class="w-full! mt-1 flex flex-col items-center">
							<div class="mpcbyclip w-full! mt-3 flex flex-col gap-1">
								<textarea class="form-control w-full!" placeholder="Paste your MPC key to validate..." bind:value={$MPCKeyValidationStore.mpcKeyByClip}></textarea>
							</div>
						</div>
					{/if}

					<div class=" w-full! mt-auto flex flex-col items-center gap-2 pt-1 text-center">
						<!-- {#if $MPCSystemInterface.signature.signingRequestedByUser} -->
						<Checkbox bind:checked={trustDevice} on:checked={() => console.log('checked')} size="sm" className="fs100" labelClass="lh-sm" text="Trust this device?" />
						<span class="fs80 lh-sm text-ceenter db mb-2" style="max-width:230px;">If trusted, your validated key will be stored on this device for faster future access.</span>
						<!-- {/if} -->
						<Button kind="primary" disabled={!allowProceed} text="Validate" size="lg" className="w-full!" onClick={() => handleImport()} />
						<Button text="Cancel" kind="default" size="xs" className="self-center" onClick={handleCancel} />
					</div>
				{/if}
			</div>
			<!-- <CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={5} speed="30s" /> -->
			<CanvasBlobBackground blur={5} speed={0.5} className="absolute top-0 left-0 w-full! !h-full z1" width="100%" height="100%" opacity={0.25} />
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

	.mpcgenloader.desktop .keyimported {
		min-width: 300px;
		max-width: 370px;
		min-height: 500px;
	}

	.mpcKeyTestEl {
		/* background: rgba(255, 255, 255, 0.75); */
		backdrop-filter: blur(20px);
		transition: background 1s ease-in-out;
	}
	.mpcKeyTestEl.finished {
		/* background: rgba(255, 255, 255, 0.85); */
	}
	.mpcKeyTestEl.success {
		/* background: rgba(255, 255, 255, 0.75); */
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
</style>
