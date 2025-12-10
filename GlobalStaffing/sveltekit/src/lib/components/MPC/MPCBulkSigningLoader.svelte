<script lang="ts">
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { Progress } from '$lib/services/elements';
	import { MPCOperationalStepsInterface, MPCSystemInterface } from './services';
	import { cancelMPCSignature } from '../Transactions/services';
	import { fly, fade } from 'svelte/transition';

	export let combined = false;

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
	class="mpcgenloader bulk-signing-loader ns floating ni ns relative flex flex-col items-center justify-end gap-1"
	class:bg-blur={!$MPCSystemInterface?.signature?.signingInProgress && !combined}
	class:additional={$MPCSystemInterface?.signature?.signingInProgress}
	class:combined
>
	<div transition:fly={{ y: 100, duration: 500 }} class="bg-blur b-r z3 shadow-ticket mb-5 flex flex-col items-center justify-center gap-1 overflow-hidden" style="pointer-events:all !important;">
		<div class="bg-blur b-r z3 relative flex flex-row items-center justify-center gap-6 px-3 py-3">
			<span class="fs90 absolute flex flex-col items-center justify-center gap-1 text-center" style="width:100% !important; top:0;">
				<Progress animated progress={prog} />
			</span>
			<div class="flex flex-col items-center justify-center gap-1">
				<h6 class="m0 p0 fs90">
					{$MPCOperationalStepsInterface.mpcBulkSigningActiveStepText}
				</h6>
			</div>
			<span class="fs80 t-6 c-p text-primary" role="button" on:click={handleAbort} on:keyup={(e) => e.key === 'Enter' && handleAbort()} tabindex="0">Abort</span>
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
