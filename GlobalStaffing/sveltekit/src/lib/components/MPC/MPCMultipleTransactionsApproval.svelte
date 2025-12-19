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
			userTriggered: true,
			approveObject: $MPCSystemInterface.signature.signingItem
		});
	};

	let modalContainer: HTMLElement;
	let modalContent: HTMLElement;
	let doneAccepted = false;
	const handleAbort = async () => {
		await cancelMPCSignature($MPCSystemInterface.signature.transactionID, true);
	};
</script>

{#if open}
	<div
		bind:this={modalContainer}
		transition:fade={{ duration: 100 }}
		class="mpcgenloader mpcVerifyPrivateKey protectkeys bg-blur floating overflow-x-h fixed flex flex-col gap-1 overflow-auto {$device.desktop ? 'items-center' : 'items-start'} "
		use:verticalCenterAlign={'mpcVerifyPrivateKeyInner'}
	>
		<div
			bind:this={modalContent}
			transition:fly={{ y: 100, duration: 500 }}
			class="mpcVerifyPrivateKeyInner mw100 step-1 bg-blur b-r z3 shadow-ticket flex flex-shrink-0 flex-col items-center justify-center gap-1 overflow-hidden"
		>
			<div class="bg-blur b-r z3 w-full! !h-full flex flex-col justify-start gap-1">
				<FlexParent direction="col" mode="app" padding={4} paddingMobile={4}>
					<FlexChild mode="header" className="mb-3 md:mb-0">
						<h3 class="fs130 md:mb-4 md:mt-2 mt-2 mb-4 flex items-center justify-center gap-2">Approval Required</h3>
					</FlexChild>

					<FlexChild mode="content">
						<div class="flex flex-col {$device.desktop ? 'gap-1' : 'gap-2'} " in:scale={{ duration: 300, start: 0.9 }}>
							<span class="t-6 fs100 db md:mt-4 mt-4 mb-2">DeFi route requires multiple transactions. Please review the transactions below and approve to proceed.</span>
							<div class="fs100 mmb-3 fs90 mb-2 flex flex-col gap-1" style="max-width: 700px">
								<span>Your MPC key will be required to sign all the necessary transactions.</span>
							</div>
							<span class="t-6 fs90">Approval Process Description</span>

							<div class="w-full! mt-mb-3 mt-1 flex flex-col gap-2 {$themeData.darkMode ? 'bg-blur-nobg' : 'bg-blur'} b-r z3 !h-full overflow-auto p-3" style="max-height:40vh">
								<div class="flex flex-col gap-2">
									{#each $MPCMultipleTransactionsApprovalStore.details?.Descriptions as transaction, index}
										<div class="fs85 w-full! flex flex-col pb-2" class:bb-1={index < $MPCMultipleTransactionsApprovalStore.details?.Descriptions.length - 1}>
											<div class="mb-1 flex flex-row items-center justify-between gap-1"></div>

											{#if transaction.Description}
												<span class="text-capitalize">{index + 1} - {JSON.parse(transaction.Description)?.Action}</span>
												{#if JSON.parse(transaction.Description)?.ToAddressDescription !== null && JSON.parse(transaction.Description)?.ToAddressDescription !== 'null' && JSON.parse(transaction.Description)?.ToAddressDescription}
													<span class="text-capitalize">Type: {JSON.parse(transaction.Description)?.ToAddressDescription}</span>
												{/if}
											{:else}
												<span class=" ">No details available.</span>
											{/if}
										</div>
									{/each}
								</div>
							</div>
						</div>
					</FlexChild>
					<FlexChild mode="footer">
						<div class="acceptNextWrapMobile mt-3 flex flex-col items-center justify-center gap-6">
							<div class=" w-full! mw100">
								<Checkbox bind:checked={doneAccepted} className="fs80" labelClass="lh-sm" text="I have reviewed the provided transactions details and approve to proceed." />
							</div>
							<Button text="Proceed" className="btn-w1 w-full!" kind="primary" size={$device.desktop ? 'xl' : 'xl'} onClick={handleSubmit} disabled={!doneAccepted} />
							<span class="fs80 t-6 c-p text-default h-default lh-1 b-r p-1" role="button" on:click={handleAbort} on:keyup={(e) => e.key === 'Enter' && handleAbort()} tabindex="0">Abort</span>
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
