<script lang="ts">
	import { fly, fade, scale } from 'svelte/transition';
	import { onMount, onDestroy } from 'svelte';
	import { device } from '$services/utilities/general';
	import { Progress } from '$lib/services/elements';
	import { accountInformation } from '$lib/services/utilities/stores';
	import { MPCOperationalStepsInterface, MPCSystemInterface, MPCOperationalAdvancedStepsInterface } from './services';
	import { cancelMPCSignature } from '../Transactions/services';
	import MPCBulkSigningLoader from './MPCBulkSigningLoader.svelte';
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import CanvasBlobBackground from '$lib/components/loaders/CanvasBlobBackground.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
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

	onMount(async () => {});
	onDestroy(async () => {});

	const autoScroll = (node?: any) => {
		if (!node) {
			node = document.querySelector('.stepGroup');
		}
		if (!node) {
			return;
		}
		const stepItem = node.querySelector('.stepItem.active');
		if (stepItem) {
			stepItem.scrollIntoView({ behavior: 'smooth', block: 'center' });
		}
	};

	$: if ($MPCOperationalAdvancedStepsInterface.eventKey) {
		autoScroll();
	}

	const handleSignatureExpand = (signature: any) => {
		let expand = false;
		if (Array.isArray(signature.details?.Descriptions) && signature.details?.Descriptions.length) {
			if (signature.details?.Descriptions.some((d: any) => d.Key === signature.details?.TxKey) && !signature.details?.IsFinished) {
				expand = true;
			} else {
				if (
					signature.details?.ExpectedTransactionsCount > 0 &&
					!signature.details?.IsFinished &&
					signature.details?.IsTxDetailsReady &&
					!signature.details?.Descriptions.some((d: any) => d.Key === signature.details?.TxKey)
				) {
					expand = true;
				} else {
					expand = false;
				}
			}
		} else if (
			signature.details?.ExpectedTransactionsCount > 0 &&
			!signature.details?.IsFinished &&
			signature.details?.IsTxDetailsReady &&
			!signature.details?.Descriptions.some((d: any) => d.Key === signature.details?.TxKey)
		) {
			// bad txKey, no match, but signing "something"
			expand = true;
		} else {
			if (signature.steps.length && !signature.details?.IsFinished && signature.details?.IsTxDetailsReady) {
				expand = true;
			}
		}
		return expand;
	};
</script>

<div transition:fade={{ duration: 100 }} class="mpcgenloader ns flex flex-col items-center justify-center gap-1" class:relative={!floating} class:fixed={floating} class:floating class:bg-blur={floating}>
	<div transition:fly={{ y: 100, duration: 500 }} class="bg-blur b-r z3 flex flex-col items-center justify-center gap-1 overflow-hidden" class:shadow-ticket={floating}>
		<div class="bg-blur b-r z3 mpcgenloaderinr w-full! flex flex-col items-center justify-center gap-1 p-4">
			{#if type !== 'signing'}
				<CubeLoader size={0.11} height={55} />
				<h6 class="mt-2 mb-0">Creating Your Wallet</h6>

				<span class="fs90 mt-1 flex items-center justify-center text-center">
					{$MPCOperationalStepsInterface.mpcSpecificActiveStepText || 'Preparing Wallet'}
				</span>
				<span class="fs90 mt-1 mb-1 flex flex-col items-center justify-center gap-1 text-center" style="width:120px !important;min-width:120px !important;">
					<Progress animated progress={prog} />
				</span>
				<span class="t-6 fs80 lh-sm text-center">This may take a minute.<br />Do not close the browser.</span>
				<span class="fs80 t-6 c-p text-primary" role="button" on:click={handleAbort} on:keyup={(e) => e.key === 'Enter' && handleAbort()} tabindex="0">Abort</span>
			{:else}
				<div class="w-full! flex flex-col items-center justify-center gap-1">
					<CubeLoader size={0.11} height={55} />
					<h6 class="mt-2 mb-3">
						{#if type === 'signing'}
							{$MPCOperationalAdvancedStepsInterface.title}
						{:else}
							Creating Your Wallet
						{/if}
					</h6>
				</div>

				<div class="w-full! mb-2 flex flex-col items-center justify-center gap-1" style:min-height="60px">
					{#if $MPCOperationalAdvancedStepsInterface.multipleSignatures}
						<div class="w-full! mb-2 flex flex-row">
							<div class="flex flex-col">
								<span class="fs80 t-6 lh-sm nowrap">Transaction {$MPCOperationalAdvancedStepsInterface.txID}</span>
								<span class="fs70 lh-sm nowrap truncate">Multiple Signatures</span>
							</div>
							{#if $MPCOperationalStepsInterface.mpcBulkSigningActiveStep > 0}
								<div in:fly|global={{ y: 50, duration: 300 }} class="fs80 t-6 ms-auto flex flex-col items-center justify-center gap-1">
									<span>{$MPCOperationalStepsInterface.mpcBulkSigningActiveStep} of {$MPCOperationalStepsInterface.mpcBulkSigningSteps}</span>
									<Progress animated progress={Math.round(($MPCOperationalStepsInterface.mpcBulkSigningActiveStep / ($MPCOperationalStepsInterface.mpcBulkSigningSteps + 1)) * 100) ?? 10} />
								</div>
							{/if}
						</div>
					{/if}
					{#if $MPCOperationalAdvancedStepsInterface.signatures.length}
						{#each $MPCOperationalAdvancedStepsInterface.signatures as signature}
							<div
								class="stepGroup w-full! b-r overflow-x-h relative flex flex-col items-start p-0"
								class:activated={signature.steps.length && !signature.details?.IsFinished && signature.details?.IsTxDetailsReady}
								use:autoScroll
							>
								<div class="w-full! shadow-ticket z3 bg-blur b-r sticky-container flex gap-1 p-2">
									{#key $MPCOperationalAdvancedStepsInterface.eventKey}
										<div class="flex flex-col" style="max-width:90%;">
											<span class="fs85 t-6 lh-sm text-capitalize">
												{#if $MPCOperationalAdvancedStepsInterface.multipleSignatures}
													{#if Array.isArray(signature.details?.Descriptions) && signature.details?.Descriptions.find((d) => d.Key === signature.details?.TxKey)?.Description}
														{JSON.parse(signature.details?.Descriptions.find((d) => d.Key === signature.details?.TxKey)?.Description ?? "{Action: 'Transaction'}").Action ?? 'Transaction'}
													{:else}
														Transaction {$MPCOperationalAdvancedStepsInterface.txID}
													{/if}
												{:else}
													Transaction {$MPCOperationalAdvancedStepsInterface.txID}
												{/if}
											</span>
											<span
												class="fs70 lh-sm {$device.desktop ? 'nowrap truncate' : 'wrap'} text-capitalize"
												data-tip={signature.details?.LastError ?? $MPCOperationalAdvancedStepsInterface.txLastError}
											>
												{#if $MPCOperationalAdvancedStepsInterface.txLastError && !signature.details?.IsFinished}
													{$MPCOperationalAdvancedStepsInterface.txLastError}
												{:else if signature.details?.LastError && !signature.details?.IsFinished}
													{signature.details?.LastError}
												{:else if signature.details?.IsTxDetailsReady}
													Signature Broadcasting
												{:else}
													Preparing Signature Broadcast
												{/if}
											</span>
										</div>

										<div class="ms-auto flex items-center justify-center gap-1">
											{#if signature.details?.IsFinished}
												<SvgIcon icon="check-circle-green" size={14} />
											{:else if $MPCOperationalAdvancedStepsInterface.txLastError && $MPCOperationalAdvancedStepsInterface.txLastErrorSeverity > 2}
												<SvgIcon icon="warning-red" size={14} />
											{:else}
												<SvgIcon icon="nopack/animated-fixed-loader" size={14} />
											{/if}
										</div>
									{/key}
								</div>

								{#if handleSignatureExpand(signature)}
									<div class="w-full! flex flex-col gap-1 p-2">
										{#each signature.steps as step, index}
											<div
												in:scale|global={{ start: 0.9, duration: 200, delay: index * 50 }}
												class="stepItem w-full! b-r relative mb-1 flex flex-col overflow-hidden p-1"
												class:bg-white={step.active}
												class:bg-default={!step.active && !step.completed}
												class:opacity-75={!step.active && !step.completed}
												class:bg-success-mid={step.completed}
												class:active={step.active}
												style=""
											>
												<div class="flex flex-row items-center gap-1">
													<span class="fs75 t-4 lh-1 flex items-center justify-center" style="width:25px; height:25px;">
														{#if step.completed}
															<SvgIcon icon="check-circle-green" size={16} />
														{:else if step.active}
															<SvgIcon icon="nopack/animated-fixed-loader" size={16} />
														{:else}
															{step.step}.
														{/if}
													</span>
													<span class="fs80 t-4" class:t-6={step.active}>{step.title}</span>
												</div>
											</div>
										{/each}
									</div>
								{/if}
							</div>
						{/each}
					{:else}
						<div class="stepGroup w-full! b-r overflow-x-h relative flex flex-col items-start p-0">
							<div class="w-full! shadow-ticket z3 bg-blur b-r sticky-container flex gap-1 p-2">
								{#key $MPCOperationalAdvancedStepsInterface.eventKey}
									<div class="flex flex-col" style="max-width:90%;">
										<span class="fs85 t-6 lh-sm text-capitalize">
											Transaction {$MPCOperationalAdvancedStepsInterface.txID}
										</span>
										<span class="fs70 lh-sm {$device.desktop ? 'nowrap truncate' : 'wrap'}" data-tip={$MPCOperationalAdvancedStepsInterface.txLastError ?? undefined}>
											{#if $MPCOperationalAdvancedStepsInterface.txLastError}
												{$MPCOperationalAdvancedStepsInterface.txLastError}
											{:else}
												Preparing Signature Broadcast
											{/if}
										</span>
									</div>
									<div class="ms-auto flex items-center justify-center gap-1">
										{#if $MPCOperationalAdvancedStepsInterface.txLastErrorSeverity > 2}
											<SvgIcon icon="warning-red" size={14} />
										{:else}
											<SvgIcon icon="nopack/animated-fixed-loader" size={14} />
										{/if}
									</div>
								{/key}
							</div>
						</div>
					{/if}
				</div>

				<span class="t-6 fs80 lh-sm text-center">This may take a minute.<br />Please do not close the browser.</span>
				<span class="fs80 t-6 c-p text-primary h-danger lh-sm b-r p-1" role="button" on:click={handleAbort} on:keyup={(e) => e.key === 'Enter' && handleAbort()} tabindex="0">Abort</span>
			{/if}
		</div>
		<CanvasBlobBackground blur={4} className="absolute top-0 left-0 w-full! !h-full" width="100%" height="100%" opacity={1} />
	</div>
</div>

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
		min-width: 330px;
		max-width: 330px;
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

	.stepGroup {
		scrollbar-width: none;
		-ms-overflow-style: none;
		scrollbar-gutter: stable;
		overflow: -moz-scrollbars-none;
		&::-webkit-scrollbar {
			display: none;
		}
	}

	.stepGroup.activated {
		max-height: 190px;
		background: #2e365817;
	}
	:global(html[data-theme='dark'] .stepGroup.activated) {
		background: #0f121ca3;
	}
</style>
