<script lang="ts">
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { Progress } from '$lib/services/elements';
	import { MPCOperationalStepsInterface, MPCSystemInterface, MPCOperationalAdvancedStepsInterface } from './services';
	import { cancelMPCSignature } from '../Transactions/services';
	import { fly, fade } from 'svelte/transition';
	import MPCBulkSigningLoader from './MPCBulkSigningLoader.svelte';
	import { isProduction } from '$services/utilities/general';

	export let floating = false;
	export let type: 'signing' | 'generating' = 'generating';

	$: totalSteps = $MPCOperationalStepsInterface.prepareStepsTotal + $MPCOperationalStepsInterface.mpcSpecificSteps;
	$: currentStep = $MPCOperationalStepsInterface.prepareStepsActive + $MPCOperationalStepsInterface.mpcSpecificActiveStep;
	$: prog = Math.round((currentStep / totalSteps) * 100) ?? 10;

	const handleAbort = async () => {
		if (type === 'signing' && $MPCSystemInterface.signature.transactionID) {
			await cancelMPCSignature($MPCSystemInterface.signature.transactionID);
		} else {
			window.location.href = '/';
		}
	};

	// let resetTimer: NodeJS.Timeout | undefined = undefined;
	onMount(async () => {
		// clearTimeout(resetTimer);
	});

	onDestroy(async () => {
		// if (resetTimer) {
		// 	clearTimeout(resetTimer);
		// }
		// resetTimer = setTimeout(
		// 	async () => {
		// 		await MPCSystemInterfaceReset();
		// 	},
		// 	10 * 60 * 1000
		// );
	});
</script>

<div transition:fade={{ duration: 100 }} class="mpcgenloader d-flex ai-c jc-c flex-column gap-1 p-r ns" class:floating class:bg-blur={floating}>
	<div transition:fly={{ y: 100, duration: 500 }} class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 overflow-hidden" class:shadow-ticket={floating}>
		<div class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 p-4 mpcgenloaderinr w100">
			{#if isProduction}
				<CubeLoader />
				<h6 class="mt-2 mb-0">
					{#if type === 'signing'}
						{$MPCOperationalStepsInterface.mpcLoaderTitle}
					{:else}
						Creating Your Wallet
					{/if}
				</h6>

				<span class="d-flex fs90 text-center ai-c jc-c mt-1">
					{$MPCOperationalStepsInterface.mpcSpecificActiveStepText || (type === 'signing' ? 'Preparing Transaction' : 'Preparing Wallet')}
				</span>
				<span class="d-flex fs90 text-center ai-c jc-c mt-1 mb-1 flex-column gap-1" style="width:120px !important;min-width:120px !important;">
					<Progress animated progress={prog} />
				</span>
				<span class="t-6 fs80 lh-sm text-center">This may take a minute.<br />Do not close the browser.</span>
				<span class="fs80 t-6 c-p text-primary" role="button" on:click={handleAbort} on:keyup={handleAbort} tabindex="0">Abort</span>
			{:else}
				<CubeLoader />
				<h6 class="mt-2 mb-0">
					{#if type === 'signing'}
						{$MPCOperationalAdvancedStepsInterface.title}
					{:else}
						Creating Your Wallet
					{/if}
				</h6>

				{#if $MPCOperationalAdvancedStepsInterface.signatures.length > 0}
					{#each $MPCOperationalAdvancedStepsInterface.signatures as signature}
						<div>
							<span class="d-flex fs90 text-center ai-c jc-c mt-1">
								{signature.details?.TxKey}
							</span>
							{#each signature.steps as step}
								<div class="d-flex ai-c jc-c flex-column gap-1" class:active={step.active && !step.completed} class:completed={step.completed}>
									<span class="d-flex fs90 text-center ai-c jc-c mt-1">
										{step.title}
									</span>
									{#if step.active}
										<Progress animated />
									{/if}
								</div>
							{/each}
						</div>
					{/each}
				{/if}

				<span class="d-flex fs90 text-center ai-c jc-c mt-1">
					{$MPCOperationalStepsInterface.mpcSpecificActiveStepText || (type === 'signing' ? 'Preparing Transaction' : 'Preparing Wallet')}
				</span>
				<span class="d-flex fs90 text-center ai-c jc-c mt-1 mb-1 flex-column gap-1" style="width:120px !important;min-width:120px !important;">
					<Progress animated progress={prog} />
				</span>
				<span class="t-6 fs80 lh-sm text-center">This may take a minute.<br />Do not close the browser.</span>
				<span class="fs80 t-6 c-p text-primary" role="button" on:click={handleAbort} on:keyup={handleAbort} tabindex="0">Abort</span>
			{/if}
		</div>
		<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} />
	</div>
</div>

{#if $MPCSystemInterface?.signature?.signingInProgress && $MPCSystemInterface?.signature?.expectedTransactionsCountAtStart > 0 && $MPCOperationalStepsInterface.mpcBulkSigningActiveStepText}
	<MPCBulkSigningLoader combined />
{/if}

<style>
	:global(.mpcgenloader.floating) {
		position: fixed !important;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		z-index: 10 !important;
		padding: 0 !important;
		margin: 0 !important;
	}
	:global(.mpcgenloaderinr) {
		min-width: 230px;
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

		animation: animatedgradient 5s ease alternate infinite;
		-webkit-animation: animatedgradient 3.5s ease alternate infinite;
		background-size: 300% 300%;
	}
</style>
