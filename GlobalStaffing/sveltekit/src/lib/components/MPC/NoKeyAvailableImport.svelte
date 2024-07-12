<script lang="ts">
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { Button, Dropzone } from '$lib/services/elements';
	import { MPCOperationalStepsInterface, MPCSystemInterface, MPCKeysImport, MPCInterface } from './services';
	import { cancelMPCSignature } from '$lib/components/Transactions/services';
	import { fly, fade } from 'svelte/transition';
	import { Approvals } from '$lib/components/Header/services';
	import { eApprovalType } from '$lib/services/misc/types';

	export let open = false;

	const _MPCKeysImport = new MPCKeysImport();
	$: mpcKeyByClip = '';
	const handleImport = async (e?) => {
		const keys = e ? e?.acceptedFiles ?? [] : [mpcKeyByClip.trim()];
		if (!keys.length) return;
		const imported = await _MPCKeysImport.importKeys(keys, false, $MPCSystemInterface.signature.importSeekKey, e ? true : false);
		if (imported) {
			const _Approvals = new Approvals();
			open = false;
			$MPCSystemInterface.signature.importKeyNeeded = open;
			await _Approvals.approve(true, $MPCSystemInterface.signature.signingItem.transactionID, eApprovalType.MPCSign);
		}
	};

	const handleCancel = () => {
		$MPCSystemInterface = new MPCInterface();
	};
</script>

{#if open}
	<div transition:fade={{ duration: 100 }} class="mpcgenloader d-flex ai-c jc-c flex-column gap-1 p-r ns bg-blur floating">
		<div transition:fly={{ y: 100, duration: 500 }} class="keyimported d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 overflow-hidden shadow-ticket">
			<div class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 p-4 c-p">
				<Dropzone accept=".bbk" customDropzone optimizeImage={false} showUploadManager={false} on:accept={(e) => handleImport(e.detail)}>
					<!-- <CubeLoader /> -->
					<h6 class="mt-2 mb-2 fs130">Missing Personal Key</h6>
					<span class="bg-default b-r px-1 py-0 lh-md fs80 t-6 mb-2">Required: BBK-{$MPCSystemInterface.signature.signingItem._accountID}</span><!-- TODO: make BBK dynamic-->
					<span class="t-4 fs100 lh-sm text-center mb-1" style="max-width:300px"> It looks like you don't have your signing wallet key or you're using a new device. </span>

					<span class="d-flex p-3 dropfilebox text-center t-6 mt-3"> Drop your personal key here to proceed </span>
					<input type="file" class="d-none" id="file" name="file" accept=".bbk" />
				</Dropzone>
				<div class="d-flex flex-column ai-c w100 mt-1">
					<span class="fs80 t-6 text-muted mb-2 lh-1">OR</span>
					<div class="mpcbyclip w100 d-flex flex-column gap-1">
						<textarea class="form-control w100" placeholder="Paste your personal key..." bind:value={mpcKeyByClip}></textarea>
						{#if mpcKeyByClip}
							<Button kind="primary" text="Proceed" size="xs" className="w100" onClick={() => handleImport()} />
						{/if}
					</div>
				</div>
				<div class="mt-3">
					<Button text="Cancel" kind="default" size="xs" onClick={handleCancel} />
				</div>
			</div>
			<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} speed="6s" />
		</div>
	</div>
{/if}

<style>
	.mpcbyclip {
		max-width: 220px;
	}
	textarea {
		height: 80px;
		max-height: 80px;
		min-height: 50px;
		font-size: 10px;

		background: transparent;
		border: 1px solid var(--bba-primary);
		color: var(--bba-primary);
	}
	.dropfilebox {
		border: 2px dashed var(--bba-primary);
		border-radius: 10px;
		max-width: 220px;
		width: 100%;
		font-size: 14px;
		color: var(--bba-primary);
	}
	/* desktop only media */
	@media (min-width: 992px) {
		:global(.mpcgenloader .keyimported:hover .dropfilebox) {
			opacity: 0.7;
		}
	}

	:global(.mpcgenloader.floating) {
		position: fixed !important;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		z-index: 100 !important;
		padding: 0 !important;
		margin: 0 !important;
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
