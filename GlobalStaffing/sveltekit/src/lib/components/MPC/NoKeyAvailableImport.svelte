<script context="module">
	import { MPCKeysImportMethodInterface as mpcinterface } from './services';
	import { get } from 'svelte/store';
	export const importKey = async () => {
		const _MPCKeysImportMethodInterface = get(mpcinterface);
		const _MPCKeysImport = new MPCKeysImport();
		const keys = _MPCKeysImportMethodInterface.droppedFileEvent ? _MPCKeysImportMethodInterface.droppedFileEvent.acceptedFiles ?? [] : [_MPCKeysImportMethodInterface.mpcKeyByClip.trim()];
		if (!keys.length) return;
		const imported = await _MPCKeysImport.importKeys(keys, false, '', _MPCKeysImportMethodInterface.droppedFileEvent ? true : false, _MPCKeysImportMethodInterface.trustDevice);
		return imported;
	};
</script>

<script lang="ts">
	import { onMount } from 'svelte';
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { Button, Dropzone, SvgIcon, Checkbox } from '$lib/services/elements';
	import { MPCSystemInterface, MPCKeysImport, MPCInterface, MPCKeysImportMethodInterface, MPCKeysImportMethod } from './services';
	import { fly, fade } from 'svelte/transition';
	import { Approvals } from '$lib/components/Header/services';
	import { eApprovalType } from '$lib/services/misc/types';
	import { helloBar } from '../elements/services';
	export let open = false;
	export let modal = true;

	const _MPCKeysImport = new MPCKeysImport();
	// $: mpcKeyByClip = '';
	$: allowProceed = $MPCKeysImportMethodInterface.mpcKeyByClip.trim().length > 0;
	$: droppedFile = '';
	// $: droppedFileEvent = undefined as any;

	onMount(() => {
		if ($MPCSystemInterface.signature.signingRequestedByUser) {
			// not signingRequestedByUser means user is importing key on his own from accounts area
			$MPCKeysImportMethodInterface.trustDevice = false;
		}
	});

	const dropped = (e?) => {
		const keys = e ? e?.acceptedFiles ?? [] : [$MPCKeysImportMethodInterface.mpcKeyByClip.trim()];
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
		const keys = $MPCKeysImportMethodInterface.droppedFileEvent ? $MPCKeysImportMethodInterface.droppedFileEvent.acceptedFiles ?? [] : [$MPCKeysImportMethodInterface.mpcKeyByClip.trim()];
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
				await _Approvals.approve(
					true,
					$MPCSystemInterface.signature.signingItem.transactionID,
					$MPCSystemInterface.signature.signingItem.id,
					eApprovalType.MPCSign,
					$MPCKeysImportMethodInterface.trustDevice,
					imported.keyPair
				);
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
	};
</script>

{#if open}
	<div transition:fade={{ duration: 100 }} class={modal ? 'mpcgenloader d-flex ai-c jc-c flex-column gap-1 p-r ns bg-blur floating' : ''}>
		<div transition:fly={{ y: 100, duration: 500 }} class="keyimported d-flex ai-c jc-c flex-column gap-1 b-r z3 overflow-hidden shadow-ticket">
			<div class="d-flex ai-c jc-c flex-column gap-1 b-r z3 p-4 c-p" style="background-color:rgb(255 255 255 / 63%); ">
				<Dropzone accept=".bbk" customDropzone optimizeImage={false} showUploadManager={false} on:accept={(e) => dropped(e.detail)}>
					{#if modal}
						<h6 class="mt-2 mb-3 fs130">Sign With Your Private Key</h6>
					{/if}
					<span class="t-4 fs80 mb-1">Required Key Identifier</span>
					<span class="bg-white b-1 br-100 px-3 py-1 lh-md fs90 t-6 mb-1" style="max-width:250px; break-word:break-all;"
						>{$MPCSystemInterface.signature.signingItem._accountID}-{$MPCSystemInterface.signature.signingItem._accountName}</span
					><!-- TODO: make BBK dynamic-->
					<!-- <span class="t-4 fs100 lh-sm text-center mb-1" style="max-width:300px"> It looks like you don't have your signing wallet key or you're using a new device. </span> -->
					{#if droppedFile}
						<span class="d-flex flex-column p-3 dropfilebox text-center t-6 mt-3 ai-c jc-c">Provided key: {droppedFile} <span class="fs80">You may proceed</span></span>
					{:else}
						<span class="d-flex p-3 dropfilebox text-center t-6 mt-3 ai-c jc-c"> Drop your BBK file here to proceed </span>
					{/if}
					<input type="file" class="d-none" id="file" name="file" accept=".bbk" />
				</Dropzone>
				{#if droppedFile}
					<span class="fs90 db mt-1 t-6" on:click={removeDroppedFile}><SvgIcon icon="trash-o" size={14} className="svg-danger" /> Remove provided file</span>
				{/if}
				{#if !droppedFile}
					<div class="d-flex flex-column ai-c w100 mt-1">
						<span class="fs80 t-6 text-muted mb-2 lh-1">OR</span>
						<div class="mpcbyclip w100 d-flex flex-column gap-1">
							<textarea class="form-control w100" placeholder="Paste your private key..." bind:value={$MPCKeysImportMethodInterface.mpcKeyByClip}></textarea>
						</div>
					</div>
				{/if}
				{#if modal}
					<div class="mt-3 w100 d-flex flex-column gap-2 ai-c text-center">
						{#if $MPCSystemInterface.signature.signingRequestedByUser}
							<Checkbox bind:checked={$MPCKeysImportMethodInterface.trustDevice} on:checked={() => console.log('checked')} size="sm" className="fs100" labelClass="lh-sm" text="Trust this device?" />
							<span class="fs80 lh-sm text-ceenter mb-2 db" style="max-width:230px;">If trusted, we will store your key on this device for faster future access.</span>
						{/if}
						<Button
							kind="primary"
							disabled={!allowProceed}
							text={$MPCSystemInterface.signature.signingRequestedByUser ? 'Proceed' : 'Sign'}
							size="lg"
							className="w100"
							onClick={() => handleImport()}
						/>
						<Button text="Cancel" kind="default" size="xs" className="align-self-center" onClick={handleCancel} />
					</div>
				{/if}
			</div>
			{#if modal}
				<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={5} speed="30s" />
			{/if}
		</div>
		{#if !modal}
			<div class="d-flex flex-column ai-c jc-c gap-2 mt-4 text-center">
				<Checkbox bind:checked={$MPCKeysImportMethodInterface.trustDevice} on:checked={() => console.log('checked')} size="sm" className="fs100" labelClass="lh-sm" text="Trust this device?" />
				<span class="fs80 lh-sm text-ceenter mb-2 db" style="max-width:230px;">If trusted, we will store your key on this device for faster future access.</span>
			</div>
		{/if}
	</div>
{/if}

<style>
	.mpcbyclip {
		max-width: 300px;
	}
	textarea {
		height: 100px;
		max-height: 100px;
		min-height: 50px;
		font-size: 12px;

		background: rgba(255, 255, 255, 0.8);
		border: 1px solid var(--bba-primary);
		color: var(--bba-primary);
	}
	.dropfilebox {
		border: 2px dashed var(--bba-primary);
		min-height: 100px;
		min-width: 250px;
		border-radius: 10px;
		max-width: 250px;
		width: 100%;
		font-size: 14px;
		color: var(--bba-primary);
		background: rgba(255, 255, 255, 0.8);
	}
	/* desktop only media */
	@media (min-width: 992px) {
		:global(.dropfilebox:hover) {
			opacity: 1;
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
