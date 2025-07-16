<script lang="ts">
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { Progress } from '$lib/services/elements';
	import { MPCOperationalStepsInterface, MPCSystemInterface } from './services';
	import { cancelMPCSignature } from '../Transactions/services';
	import { fly, fade } from 'svelte/transition';

	export let combined = false;

	// $MPCOperationalStepsInterface.prepareStepsTotal = 10;
	// $MPCOperationalStepsInterface.prepareStepsActive = 1;
	// $MPCOperationalStepsInterface.activeStepText = 'Signing Transaction 1 of 10';

	$: totalSteps = $MPCOperationalStepsInterface.mpcBulkSigningSteps;
	$: currentStep = $MPCOperationalStepsInterface.mpcBulkSigningActiveStep;
	$: prog = Math.round((currentStep / totalSteps) * 100) ?? 10;

	const handleAbort = async () => {
		if ($MPCSystemInterface.signature.transactionID) {
			await cancelMPCSignature($MPCSystemInterface.signature.transactionID);
		}
		window.location.href = '/';
	};
</script>

<div
	transition:fade={{ duration: 100 }}
	class="mpcgenloader bulk-signing-loader d-flex ai-c jc-e flex-column gap-1 p-r ns floating ni ns"
	class:bg-blur={!$MPCSystemInterface?.signature?.signingInProgress && !combined}
	class:additional={$MPCSystemInterface?.signature?.signingInProgress}
	class:combined
>
	<div transition:fly={{ y: 100, duration: 500 }} class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 overflow-hidden shadow-ticket mb-5" style="pointer-events:all !important;">
		<div class="d-flex ai-c jc-c flex-row gap-3 bg-blur b-r z3 px-3 py-3 p-r">
			<span class="d-flex fs90 text-center ai-c jc-c flex-column gap-1 p-a" style="width:100% !important; top:0;">
				<Progress animated progress={prog} />
			</span>
			<div class="d-flex ai-c jc-c flex-column gap-1">
				<!-- <CubeLoader /> -->
				<h6 class="m0 p0 fs90">
					{$MPCOperationalStepsInterface.mpcBulkSigningActiveStepText}
				</h6>
				<!-- <span class="d-flex fs90 text-center ai-c jc-c mt-1">
					{$MPCOperationalStepsInterface.activeStepText}
				</span> -->

				<!-- <span class="t-6 fs80 lh-sm text-center">This may take a while.</span> -->
			</div>
			<span class="fs80 t-6 c-p text-primary" role="button" on:click={handleAbort} on:keyup={handleAbort} tabindex="0">Abort</span>
		</div>
		<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} />
	</div>
</div>

<style>
	:global(.mpcgenloader.bulk-signing-loader) {
		position: fixed !important;
		z-index: 10;
	}
	:global(.mpcgenloader.bulk-signing-loader.additional) {
		z-index: 11 !important;
	}
	:global(.mpcgenloader.bulk-signing-loader.additional:before) {
		display: none !important;
	}

	:global(.mpcgenloader.combined:before) {
		display: none !important;
	}
</style>
