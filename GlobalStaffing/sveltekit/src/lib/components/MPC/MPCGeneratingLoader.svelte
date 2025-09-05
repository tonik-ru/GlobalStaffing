<script lang="ts">
	import { fly, fade, scale } from 'svelte/transition';
	import { onMount, onDestroy } from 'svelte';
	import { isProduction } from '$services/utilities/general';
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
		// await MPCSystemInterfaceReset();
	});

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
				expand = false;
			}
		} else {
			if (signature.steps.length && !signature.details?.IsFinished && signature.details?.IsTxDetailsReady) {
				expand = true;
			}
		}
		return expand;
	};
</script>

<div transition:fade={{ duration: 100 }} class="mpcgenloader d-flex ai-c jc-c flex-column gap-1 p-r ns" class:floating class:bg-blur={floating}>
	<div transition:fly={{ y: 100, duration: 500 }} class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 overflow-hidden" class:shadow-ticket={floating}>
		<div class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 p-4 mpcgenloaderinr w100">
			{#if isProduction && $accountInformation.uid !== 37 && $accountInformation.uid !== 386 && $accountInformation.uid !== 14}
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
				<CubeLoader size={0.11} height={55} />
				<h6 class="mt-2 mb-3">
					{#if type === 'signing'}
						{$MPCOperationalAdvancedStepsInterface.title}
					{:else}
						Creating Your Wallet
					{/if}
				</h6>

				<!-- <div class="d-flex w100 gap-1 mb-2">
					<div class="stepGroup d-flex flex-column w100 b-r p-0 ai-s overflow-x-h p-r" style="max-height:190px; background:#2e365817;">
						<div class="d-flex w100 p-2 gap-1 shadow-ticket z3 bg-blur b-r sticky-container">
							<div class="d-flex flex-column">
								<span class="fs85 t-6 lh-sm">Transaction 1234565</span>
								<span class="fs70 lh-sm">Preparing Transaction</span>
							</div>
							<div class="d-flex ai-c jc-c ms-auto gap-1">
								<SvgIcon icon="nopack/animated-fixed-loader" size={14} />
							</div>
						</div>

						<div class="d-flex flex-column w100 gap-1 p-2">
							<div class="d-flex flex-column w100 p-1 bg-success-mid b-r p-r overflow-hidden mb-1" style="">
								<div class="d-flex flex-row gap-1 ai-c">
									<span class="d-flex fs80 t-4 ai-c jc-c lh-1" style="width:25px; height:25px;">
										<SvgIcon icon="check-circle-green" size={16} />
									</span>
									<span class="fs80 t-4">Initiating secure signature broadcast</span>
								</div>
							</div>

							<div class="d-flex flex-column w100 p-1 bg-white b-r p-r overflow-hidden mb-1">
								<div class="d-flex flex-row gap-1 ai-c">
									<span class="d-flex fs80 t-4 ai-c jc-c lh-1" style="width:25px; height:25px;">
										<SvgIcon icon="nopack/animated-fixed-loader" size={16} />
									</span>
									<span class="fs80 t-6">Signature broadcast</span>
								</div>
							</div>

							<div class="d-flex flex-column w100 p-1 bg-default b-r p-r overflow-hidden mb-1">
								<div class="d-flex flex-row gap-1 ai-c">
									<span class="d-flex fs80 t-4 ai-c jc-c lh-1" style="width:25px; height:25px;">3.</span>
									<span class="fs80 t-4">Signature broadcast</span>
								</div>
							</div>

							<div class="d-flex flex-column w100 p-1 bg-default b-r p-r overflow-hidden">
								<div class="d-flex flex-row gap-1 ai-c">
									<span class="d-flex fs80 t-4 ai-c jc-c lh-1" style="width:25px; height:25px;">4.</span>
									<span class="fs80 t-4">Finalizing signature</span>
								</div>
							</div>
						</div>
					</div>
				</div> -->

				{#if $MPCOperationalAdvancedStepsInterface.multipleSignatures}
					<div class="d-flex flex-row w100 mb-2">
						<div class="d-flex flex-column">
							<span class="fs80 t-6 lh-sm nowrap">Transaction {$MPCOperationalAdvancedStepsInterface.txID}</span>
							<span class="fs70 lh-sm nowrap text-truncate">Multiple Signatures</span>
						</div>
						{#if $MPCOperationalStepsInterface.mpcBulkSigningActiveStep > 0}
							<div in:fly|global={{ y: 50, duration: 300 }} class="d-flex flex-column ai-c jc-c ms-auto gap-1 fs80 t-6">
								<span>{$MPCOperationalStepsInterface.mpcBulkSigningActiveStep} of {$MPCOperationalStepsInterface.mpcBulkSigningSteps}</span>
								<Progress animated progress={Math.round(($MPCOperationalStepsInterface.mpcBulkSigningActiveStep / ($MPCOperationalStepsInterface.mpcBulkSigningSteps + 1)) * 100) ?? 10} />
							</div>
						{/if}
					</div>
				{/if}

				<div class="d-flex flex-column w100 gap-1 mb-2">
					<!-- {#key $MPCOperationalAdvancedStepsInterface.eventKey} -->
					{#if $MPCOperationalAdvancedStepsInterface.signatures.length}
						{#each $MPCOperationalAdvancedStepsInterface.signatures as signature}
							{#key $MPCOperationalAdvancedStepsInterface.eventKey}
								<div
									class="stepGroup d-flex flex-column w100 b-r p-0 ai-s overflow-x-h p-r"
									class:activated={signature.steps.length && !signature.details?.IsFinished && signature.details?.IsTxDetailsReady}
									use:autoScroll
								>
									<div class="d-flex w100 p-2 gap-1 shadow-ticket z3 bg-blur b-r sticky-container">
										<div class="d-flex flex-column" style="max-width:90%;">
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
											<span class="fs70 lh-sm nowrap text-truncate text-capitalize" data-tip={signature.details?.LastError ?? $MPCOperationalAdvancedStepsInterface.txLastError}>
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
										<div class="d-flex ai-c jc-c ms-auto gap-1">
											{#if signature.details?.IsFinished}
												<SvgIcon icon="check-circle-green" size={14} />
											{:else if $MPCOperationalAdvancedStepsInterface.txLastError && $MPCOperationalAdvancedStepsInterface.txLastErrorSeverity > 2}
												<SvgIcon icon="warning-red" size={14} />
											{:else}
												<SvgIcon icon="nopack/animated-fixed-loader" size={14} />
											{/if}
										</div>
									</div>

									{#if handleSignatureExpand(signature)}
										<div class="d-flex flex-column w100 gap-1 p-2">
											{#each signature.steps as step, index}
												<div
													in:scale|global={{ start: 0.9, duration: 200, delay: index * 50 }}
													class="stepItem d-flex flex-column w100 p-1 b-r p-r overflow-hidden mb-1"
													class:bg-white={step.active}
													class:bg-default={!step.active && !step.completed}
													class:opacity-75={!step.active && !step.completed}
													class:bg-success-mid={step.completed}
													class:active={step.active}
													style=""
												>
													<div class="d-flex flex-row gap-1 ai-c">
														<span class="d-flex fs75 t-4 ai-c jc-c lh-1" style="width:25px; height:25px;">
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

											<!-- <div class="d-flex flex-column w100 p-1 bg-white b-r p-r overflow-hidden mb-1">
									<div class="d-flex flex-row gap-1 ai-c">
										<span class="d-flex fs80 t-4 ai-c jc-c lh-1" style="width:25px; height:25px;">
											<SvgIcon icon="nopack/animated-fixed-loader" size={16} />
										</span>
										<span class="fs80 t-6">Signature broadcast</span>
									</div>
								</div>

								<div class="d-flex flex-column w100 p-1 bg-default b-r p-r overflow-hidden mb-1">
									<div class="d-flex flex-row gap-1 ai-c">
										<span class="d-flex fs80 t-4 ai-c jc-c lh-1" style="width:25px; height:25px;">3.</span>
										<span class="fs80 t-4">Signature broadcast</span>
									</div>
								</div>

								<div class="d-flex flex-column w100 p-1 bg-default b-r p-r overflow-hidden">
									<div class="d-flex flex-row gap-1 ai-c">
										<span class="d-flex fs80 t-4 ai-c jc-c lh-1" style="width:25px; height:25px;">4.</span>
										<span class="fs80 t-4">Finalizing signature</span>
									</div>
								</div> -->
										</div>
									{/if}
								</div>

								<!-- <div>
							<span class="d-flex fs90 text-center ai-c jc-c mt-1">
								{signature.details?.TxKey || signature.details?.TxDetails || `Transaction ${signature.details?.TransactionId ?? ''}`}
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
						</div> -->
							{/key}
						{/each}
					{:else}
						<div class="stepGroup d-flex flex-column w100 b-r p-0 ai-s overflow-x-h p-r">
							<div class="d-flex w100 p-2 gap-1 shadow-ticket z3 bg-blur b-r sticky-container">
								{#key $MPCOperationalAdvancedStepsInterface.eventKey}
									<div class="d-flex flex-column" style="max-width:90%;">
										<span class="fs85 t-6 lh-sm text-capitalize">
											Transaction {$MPCOperationalAdvancedStepsInterface.txID}
										</span>
										<span class="fs70 lh-sm nowrap text-truncate">
											{#if $MPCOperationalAdvancedStepsInterface.txLastError}
												{$MPCOperationalAdvancedStepsInterface.txLastError}
											{:else}
												Preparing Signature Broadcast
											{/if}
										</span>
									</div>
									<div class="d-flex ai-c jc-c ms-auto gap-1">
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
					<!-- {/key} -->
				</div>

				<!-- <span class="d-flex fs90 text-center ai-c jc-c mt-1">
					{$MPCOperationalStepsInterface.mpcSpecificActiveStepText || (type === 'signing' ? 'Preparing Transaction' : 'Preparing Wallet')}
				</span>
				<span class="d-flex fs90 text-center ai-c jc-c mt-1 mb-1 flex-column gap-1" style="width:120px !important;min-width:120px !important;">
					<Progress animated progress={prog} />
				</span> -->
				<span class="t-6 fs80 lh-sm text-center">This may take a minute.<br />Please do not close the browser.</span>
				<span class="fs80 t-6 c-p text-primary h-danger lh-sm p-1 b-r" role="button" on:click={handleAbort} on:keyup={handleAbort} tabindex="0">Abort</span>
			{/if}
		</div>
		<!-- <CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} /> -->
		<CanvasBlobBackground blur={4} className="position-absolute top-0 left-0 w-100 h-100" width="100%" height="100%" opacity={1} />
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
