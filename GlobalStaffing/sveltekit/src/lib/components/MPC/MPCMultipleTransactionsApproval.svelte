<script lang="ts">
	import { eApprovalType } from '$lib/services/misc/types';
	import { fly, fade, scale } from 'svelte/transition';
	import { device } from '$lib/services/utilities/general';
	import { MPCMultipleTransactionsApprovalStore, MPCSystemInterface } from './services';
	import { cancelMPCSignature } from '../Transactions/services';
	import Modal from '$elements/Modal.svelte';
	import FlexParent from '$components/elements/FlexShell/FlexParent.svelte';
	import FlexChild from '$components/elements/FlexShell/FlexChild.svelte';
	import Checkbox from '$components/elements/Checkbox.svelte';
	import { themeData } from '$lib/services/utilities/stores';
	import Button from '$components/elements/Button.svelte';
	import CubeLoader from '$components/loaders/CubeLoader.svelte';
	import { FormatString } from '$services/utilities/format';
	import { Approvals } from '$lib/components/Header/services';
	import { verticalCenterAlign } from '$lib/services/misc/window-stores/viewport-height';
	import { E } from '../../../../build/_app/immutable/chunks/scheduler.DZnYZHjM';

	export let open: boolean = false;

	const handleSubmit = async () => {
		const core = new Approvals();
		$MPCSystemInterface.signature.multipleTransactionsApproved = true;
		$MPCMultipleTransactionsApprovalStore.open = false;
		await core.approve({
			approve: $MPCSystemInterface.signature.multipleTransactionsApproved,
			transactionID: $MPCSystemInterface.signature.transactionID,
			approveID: $MPCSystemInterface.signature.signingItem.id,
			action: eApprovalType.MPCSign,
			userTriggered: true
		});

		// 	const approve = async (e: boolean, item: ServerAPI.Transactions.processTransactionSignatureResponse, action) => {
		// 	clearTimeout(approveTmr);
		// 	approveTmr = setTimeout(async () => {
		// 		if (!core) {
		// 			core = new Approvals();
		// 		}
		// 		await core.approve(e, item.transactionID ?? 0, item.id, action);
		// 		await core.getApprovals(true);
		// 		const combineApprovals = [...$AnnouncementsInterface.approvals.data, ...$AnnouncementsInterface.mpcSignatures.data];
		// 		let transactionID_isolated = false;
		// 		if (item.transactionID && $AnnouncementsInterface.approvals.states.transactionID === item.transactionID) {
		// 			$AnnouncementsInterface.approvals.states.transactionID = -1;
		// 			transactionID_isolated = true;
		// 		}
		// 		if (!combineApprovals.length || transactionID_isolated) {
		// 			const approvalsMethods = new ApprovalMethods();
		// 			$AnnouncementsInterface.approvals.states = approvalsMethods.states;
		// 		}
		// 		dispatch('approve', { item });
		// 	}, 100);
		// };
	};

	let modalContainer: HTMLElement;
	let modalContent: HTMLElement;
	// let useTopAlignment = false;
	let doneAccepted = false;

	// const updateAlignment = () => {
	// 	if (modalContainer && modalContent) {
	// 		const windowHeight = window.innerHeight;
	// 		const contentHeight = modalContent.offsetHeight;
	// 		useTopAlignment = contentHeight > windowHeight;
	// 	}
	// };

	const handleAbort = async () => {
		await cancelMPCSignature($MPCSystemInterface.signature.transactionID, true);
	};
</script>

{#if open}
	<div
		bind:this={modalContainer}
		transition:fade={{ duration: 100 }}
		class="mpcgenloader mpcVerifyPrivateKey protectkeys d-flex flex-column gap-1 p-r bg-blur floating overflow-auto overflow-x-h {$device.desktop ? 'ai-c' : 'ai-s'} "
		use:verticalCenterAlign={'mpcVerifyPrivateKeyInner'}
	>
		<div
			bind:this={modalContent}
			transition:fly={{ y: 100, duration: 500 }}
			class="mpcVerifyPrivateKeyInner mw100 step-1 d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 overflow-hidden shadow-ticket flex-shrink-0"
		>
			<div class="d-flex flex-column jc-s gap-1 bg-blur b-r z3 w100 h100">
				<FlexParent direction="column" mode="app" padding={4} paddingMobile={4}>
					<FlexChild mode="header" className="mb-3 mb-md-0">
						<h3 class="d-flex gap-2 fs130 ai-c ai-c jc-c mb-4 mb-md-3 mt-2 mt-md-2">Approval Required</h3>

						<!-- <div class="d-flex w100 flex-column gap-2 AlignCenter br-100 p-2 w70 bg-blur-thin" style=" zoom:0.85;">
							<StepsBar
								className="mt-4"
								steps={[
									{ step: 1, name: 'Store Private Key' },
									{ step: 2, name: 'Verify Signature' }
								]}
								bind:activeStep
							/>
						</div> -->
					</FlexChild>

					<FlexChild mode="content">
						<div class="d-flex flex-column gap-{$device.desktop ? 1 : 2} " in:scale={{ duration: 300, start: 0.9 }}>
							<span class="t-6 fs100 db mt-4 mt-md-3 mb-2">DeFi route requires multiple transactions. Please review the transactions below and approve to proceed.</span>
							<!-- <span class="t-6 fs110 db mt-1">Your BBK private key is essential for signing transactions and accessing your wallet. </span> -->
							<!-- <h6 class="fs100">Make sure to save and keep your <u class="">BBK private key safe!</u></h6> -->
							<!-- <span class="t-4 fs110 lh-sm text-center mb-3 mt-2" style="max-width:350px">Your <b>{$DownloadMPCKeyInterface?.account?.account?.name ?? 'new'}</b> wallet is ready.</span> -->
							<!-- <span class="t-4 fs110 lh-sm text-center mb-3" style="max-width:300px">Keep your personal keys safe for easy recovery or device transfers.</span> -->
							<div class="fs100 d-flex flex-column gap-1 mmb-3 fs90 mb-2" style="max-width: 700px">
								<span>Your MPC key will be required to sign all the necessary transactions.</span>
								<!-- <span class="mt-2 fs90">Optionally, you can mark this device as trusted during your first transaction, which will store your key securely on your device for future easy access.</span> -->
							</div>
							<span class="t-6 fs90">Approval Process Description</span>

							<div class="d-flex w100 flex-column gap-2 mt-1 mt-mb-3 {$themeData.darkMode ? 'bg-blur-nobg' : 'bg-blur'} b-r z3 p-3 h100 overflow-auto" style="max-height:40vh">
								<!-- <span class=" t-6 db mb-1 d-flex flex-column flex-md-row gap-1 ai-c lh-1">
									<span class="d-flex gap-1 ai-c mmb-2 fs90">
										Transaction Details:
									</span>
								</span> -->
								<div class="d-flex flex-column gap-2">
									{#each $MPCMultipleTransactionsApprovalStore.details?.Descriptions as transaction, index}
										<div class="d-flex flex-column fs85 w100 pb-2" class:bb-1={index < $MPCMultipleTransactionsApprovalStore.details?.Descriptions.length - 1}>
											<div class="d-flex flex-row gap-1 jc-between ai-c mb-1">
												<!-- <span class="t-5">Transaction {index + 1}</span> -->
												<!-- {#if transaction.Description}
													{#if JSON.parse(transaction.Description)?.Amount && JSON.parse(transaction.Description)?.CoinCode}
														<span class="t-6 fs100"
															>{FormatString.Currency(JSON.parse(transaction.Description)?.Amount, { currency: JSON.parse(transaction.Description)?.CoinCode, forceCrypto: true })}</span
														>
													{/if}
												{/if} -->
											</div>

											{#if transaction.Description}
												<span class="text-capitalize">{index + 1} - {JSON.parse(transaction.Description)?.Action}</span>
												{#if JSON.parse(transaction.Description)?.ToAddressDescription !== null && JSON.parse(transaction.Description)?.ToAddressDescription !== 'null' && JSON.parse(transaction.Description)?.ToAddressDescription}
													<span class="text-capitalize">Type: {JSON.parse(transaction.Description)?.ToAddressDescription}</span>
												{/if}
												<!-- <span class=" ">From: {JSON.parse(transaction.Description)?.FromAddress}</span>
												<span class=" ">To: {JSON.parse(transaction.Description)?.ToAddress}</span> -->
											{:else}
												<span class=" ">No details available.</span>
											{/if}
										</div>
									{/each}
									<!-- <div class="flex-1 d-flex flex-column gap-1">
										<span class="t-6 fs90 db mb-2 text-center text-md-start">Ways to store your key</span>
										<Button
											text="Copy to Clipboard"
											iconAlign="left"
											className=""
											clipboard={$DownloadMPCKeyInterface.keyString}
											kind="primary wire {$themeData.darkMode ? 'light' : ''}"
											icon="clipboard"
										/>
										<span class="t-6 fs70 db lh-1 text-center text-muted">OR</span>
										<Button text="Download as File (BBK)" icon="outline/file-upload" kind="primary wire {$themeData.darkMode ? 'light' : ''}" onClick={handleDownload} />
										<span class="t-4 mt-1 fs80 db lh-sm text-center">For extra security, it is recommended to store the private key in a secure vault and download the file.</span>
										<SectionReveal text="Show Private Key" textOnShow="Hide Private Key" className="mt-2">
											<div class="flex-1 d-flex flex-column gap-1">
												<textarea bind:this={textArea} class="form-control w100 fs80" readonly style="height:155px;" on:focus={handleTextAreaFocus}>{$DownloadMPCKeyInterface.keyString}</textarea>
											</div>
										</SectionReveal>
									</div> -->
								</div>
							</div>
							<!-- <div class="mt-3" style="max-width: 700px">
								<span class="t-6 fs120 db mt-1 mb-2">How will I use my key?</span>
								<span class="db">Each time you interact with your wallet, you will need to provide your private key, either by pasting it from your secure vault or uploading the BBK file.</span>
								<span class="db mt-2 fs90 lh-sm">
									Optionally, you can mark your device as trusted when providing your private key, securely storing it on the device for easier and faster future access.</span
								> 
							</div> -->
						</div>
					</FlexChild>
					<FlexChild mode="footer">
						<div class="acceptNextWrapMobile mt-3 d-flex ai-c jc-c flex-column gap-3">
							<div class=" w100 mw100">
								<Checkbox bind:checked={doneAccepted} className="fs80" labelClass="lh-sm" text="I have reviewed the provided transactions details and approve to proceed." />
							</div>
							<Button text="Proceed" className="btn-w1 w100" kind="primary" size={$device.desktop ? 'xl' : 'xl'} onClick={handleSubmit} disabled={!doneAccepted} />
							<span class="fs80 t-6 c-p text-default h-default p-1 lh-1 b-r" role="button" on:click={handleAbort} on:keyup={(e) => e.key === 'Enter' && handleAbort()} tabindex="0">Abort</span>
						</div>
					</FlexChild>
				</FlexParent>
			</div>
			<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={8} speed="100s" />
		</div>
	</div>
{/if}

<style>
	/* desktop only media */
	@media (min-width: 992px) {
		.mpcVerifyPrivateKeyInner {
			width: 450px;
			min-height: 700px;
			transition: all 0.3s ease-in-out;
		}
		.mpcVerifyPrivateKeyInner.step-2 {
			width: 400px;
			min-height: 550px;
		}
		:global(.mpcgenloader .keyimported:hover .dropfilebox) {
			opacity: 0.7;
		}

		:global(.mpcVerifyPrivateKey) {
			min-width: 500px;
			transition: all 0.3s ease-in-out;
		}
	}

	@media (max-width: 992px) {
		/* .acceptNextWrapMobile {
			position: fixed;
			bottom: 0;
		} */
	}

	:global(.mpcgenloader.protectkeys.floating:before) {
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

		animation: animatedgradient 7s ease alternate infinite !important;
		-webkit-animation: animatedgradient 7s ease alternate infinite !important;
		background-size: 300% 300%;
	}

	.mpcgenloader {
		padding: 1rem 0; /* Add some padding to prevent content from touching the edges when aligned to top */
	}
</style>
