<script lang="ts">
	import { eTransactionStatus } from '$lib/services/misc/types';
	import { onMount, onDestroy } from 'svelte';
	import Label from '$elements/Label.svelte';
	import Button from '$elements/Button.svelte';
	import { PaymentsInterface } from '../services';
	import { FormatString } from '$lib/services/utilities/format';
	import { gotoAdvanced } from '$lib/services/utilities/urls';
	import { getTransactionDetails } from '$components/Transactions/services';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import WalletAddress from '$elements/WalletAddress.svelte';
	import TransactionStatus from '$components/Transactions/elements/TransactionStatus.svelte';
	import Storage from '$services/utilities/storage';
	import { AnnouncementsInterface } from '$lib/components/Header/services';
	import { device } from '$lib/services/utilities/general';
	import { fly } from 'svelte/transition';
	import ApprovalTicket from '$components/Header/elements/ApprovalTicket.svelte';

	let isMounted = false;
	const storage = new Storage();
	let pollingTimeout: ReturnType<typeof setTimeout> | null = null;
	let isPolling = false;

	onMount(() => {
		isMounted = true;
		transactionDetails();
	});

	onDestroy(() => {
		if (pollingTimeout) {
			clearTimeout(pollingTimeout);
			pollingTimeout = null;
		}
	});

	let txDetails = undefined as Transactions.iTransactionView1 | undefined;

	const transactionDetails = async () => {
		if (isPolling) return;
		try {
			isPolling = true;
			if (!$PaymentsInterface.transactionResults?.transactionID && storage.get('$PaymentsInterface')) {
				$PaymentsInterface = JSON.parse(storage.get('$PaymentsInterface') ?? '{}');
			}
			if ($PaymentsInterface.transactionResults?.transactionID) {
				const _txDetails = await getTransactionDetails($PaymentsInterface.transactionResults.transactionID, { cache: true, cacheMaxAgeSeconds: 8 });
				txDetails = _txDetails?.transactions?.[0] ?? undefined;
				console.log(txDetails);
				if (!txDetails) {
					gotoAdvanced('/payments');
					return;
				}
				if (txDetails?.confirmStatus !== eTransactionStatus.Complete && txDetails?.confirmStatus !== eTransactionStatus.Cancelled) {
					if (pollingTimeout) {
						clearTimeout(pollingTimeout);
					}
					pollingTimeout = setTimeout(() => {
						isPolling = false;
						transactionDetails();
					}, 10000);
				} else {
					isPolling = false;
				}
			} else {
				isPolling = false;
			}
		} catch (error) {
			console.error('Error polling transaction details:', error);
			isPolling = false;
			if (pollingTimeout) {
				clearTimeout(pollingTimeout);
			}
			pollingTimeout = setTimeout(() => {
				transactionDetails();
			}, 10000);
		}
	};

	let approval: ServerAPI.Transactions.processTransactionSignatureResponse = {} as ServerAPI.Transactions.processTransactionSignatureResponse;
	$: findMatchApproval = () => {
		let approvalAvailable = false;
		const combineApprovals = [...$AnnouncementsInterface.approvals.data, ...$AnnouncementsInterface.mpcSignatures.data];
		if (combineApprovals.length && combineApprovals.find((i) => i.transactionID == $PaymentsInterface.transactionResults?.transactionID)) {
			approvalAvailable = true;
			approval = combineApprovals.find((i) => i.transactionID == $PaymentsInterface.transactionResults?.transactionID) as ServerAPI.Transactions.processTransactionSignatureResponse;
		}
		console.log('%csrclibcomponentsPaymentsWizard.svelte:147 approvalAvailable', 'color: #007acc;', approvalAvailable);
		return approvalAvailable;
	};
</script>

{#if isMounted}
	<div id="successMessage" class="d-flex flex-column gap-4 justify-content-start justify-content-md-center w100 flex-1 flex-md-0">
		<div class="d-flex flex-column flex-md-row jc-s ai-c gap-3 mb-0 mb-md-3">
			<SvgIcon icon="/nopack/animated-success" size={$device.desktop ? 40 : 70} className="" />
			<div class="d-flex flex-column flex-md-row gap-1 jc-between ai-c w100">
				<div class="d-flex flex-column gap-1 jc-c align-items-center align-items-md-start">
					<span class="m-0 p-0 fs120 t-6 lh-1">Transfer Initiated</span>
					{#if txDetails?.id}
						<span class="fs85 lh-1 t-5">Transaction ID {txDetails.id}</span>
					{/if}
				</div>
				{#if txDetails?.confirmStatus}
					<span class="fs80 t-6 mt-3 mt-md-0">
						<span class="fs85 t-4 lh-md mb-1 db text-center text-md-end">Transaction Status</span>
						<TransactionStatus transaction={txDetails} iconSize={14} className="justify-content-center justify-content-md-end" />
					</span>
				{/if}
			</div>
		</div>

		{#if $PaymentsInterface.transactionResults}
			<div id="destinationBox" class="d-flex flex-row b-1 p-3 p-md-4 b-r gap-3 bg-frame ai-s jc-between {$device.desktop ? '' : 'fs85'}">
				{#if $PaymentsInterface.ui.wizardType === 0}
					{#if $PaymentsInterface.transactionResults._toAccount}
						<div class="d-flex flex-column text-start">
							<Label text="Destination Wallet" className="p-0 m-0" />
							<span class="fs100 t-6 db w100 lh-sm">{$PaymentsInterface.transactionResults._toAccount.displayNameDashboard}</span>
							{#if $PaymentsInterface.transactionResults._toAccount.address}
								<span class="fs85 t-6 db w100 lh-sm"
									><WalletAddress
										shorten
										address={$PaymentsInterface.transactionResults._toAccount.address}
										coinCode={$PaymentsInterface.transactionResults.toCoin.coinCode}
										network={$PaymentsInterface.transactionResults.toCoin.network}
									/></span
								>
							{/if}
						</div>

						{#if $PaymentsInterface.estimate}
							<div class="d-flex flex-column jc-s ai-e">
								<span class="fs110 t-6 lh-sm"
									>{FormatString.Currency($PaymentsInterface.estimate.toAmount, { forceCrypto: true, currency: $PaymentsInterface.transactionResults.toCoin.coinCode })}</span
								>
								<span class="fs90 t-6 lh-sm">~{FormatString.Currency($PaymentsInterface.estimate.toAmountFiat)}</span>
								<span class="fs85 lh-1 mt-1">Fees: ~{FormatString.Currency($PaymentsInterface.estimate.fromFeesFiat)}</span>
							</div>
						{/if}
					{/if}
				{:else if $PaymentsInterface.transactionResults?.profile}
					<div class="d-flex flex-column text-start">
						<Label text="Recipient Information" className="p-0 m-0" />
						<span class="fs100 t-6 db w100 lh-sm">{$PaymentsInterface.recipient?.name}</span>
						{#if $PaymentsInterface.ui.settings.isSpritz}
							<span class="fs85 t-6 db w100 text-start">{$PaymentsInterface.transaction?._profile?.name}</span>
							<span class="fs70 t-4 db w100 text-start">{$PaymentsInterface.transaction?._profile?.description}</span>
						{:else if $PaymentsInterface.transactionResults?.toAddress}
							<span class="fs85 t-6 db w100 lh-sm">{$PaymentsInterface.transactionResults?.toAddress}</span>
						{:else if $PaymentsInterface.transactionResults?.profile?.toAddress}
							<span class="fs85 t-6 db w100 lh-sm">{$PaymentsInterface.transactionResults.profile.toAddress}</span>
						{/if}
					</div>
					{#if $PaymentsInterface.estimate}
						<div class="d-flex flex-column jc-s ai-e">
							{#if $PaymentsInterface.transactionResults?.profile}
								<span class="fs110 t-6 lh-sm"
									>{FormatString.Currency($PaymentsInterface.estimate.toAmount, { forceCrypto: true, currency: $PaymentsInterface.transactionResults.profile.toCoinCode })}</span
								>
								<span class="fs90 t-6 lh-sm">~{FormatString.Currency($PaymentsInterface.estimate.toAmountFiat)}</span>
								<span class="fs85 lh-1 mt-1">Fees: ~{FormatString.Currency($PaymentsInterface.estimate.fromFeesFiat)}</span>
							{:else}
								<span class="fs110 t-6 lh-sm"
									>{FormatString.Currency($PaymentsInterface.estimate.toAmount, { forceCrypto: true, currency: $PaymentsInterface.transactionResults.toCoin.coinCode })}</span
								>
								<span class="fs90 t-6 lh-sm">~{FormatString.Currency($PaymentsInterface.estimate.toAmountFiat)}</span>
								<span class="fs85 lh-1 mt-1">Fees: ~{FormatString.Currency($PaymentsInterface.estimate.fromFeesFiat)}</span>
							{/if}
						</div>
					{/if}
				{/if}
			</div>
		{/if}

		{#key $AnnouncementsInterface.approvals.states.key}
			{#if findMatchApproval()}
				<div in:fly={{ y: -50 }} class="d-flex flex-column position-relative {$device.desktop ? '' : 'fs80'}">
					<span class="fs90 t-6 lh-md bg-primary-alt px-2 py-1 b-r w100 AlignCenter w100 bbl0 bbr0 d-flex flex-row ai-c jc-c gap-2" style="max-width:97%;">
						<SvgIcon icon="outline/user-check" size={14} className="p-r" />
						New Pending Approval
					</span>
					<ApprovalTicket {approval} size="sm" className="w100 p-2 p-md-4 z2 b-primary-alt" approveButtonType="primary alt" />
				</div>
			{/if}
		{/key}

		{#if txDetails?.id}
			<!-- <div class="transactionStatusCheck d-flex flex-column mx-auto gap-2 mt-3"> -->
			<!-- <div class="transactionStatusCheckItem txid d-flex flex-row gap-2 ai-s jc-cs t-5">
					<SvgIcon icon="check-circle-green" size={14} />
					<span class="d-flex flex-column lh-sm">
						Transaction Initiated
						<span class="fs90 lh-1">ID: {txDetails.id}</span>
					</span>
				</div>

				<div class="transactionStatusCheckItem d-flex flex-column ai-s jc-c t-5">
					<TransactionStatus transaction={txDetails} iconSize={14} /> -->

			<!-- {#key $AnnouncementsInterface.approvals.states.key}
						{#if findMatchApproval()}
							<div class="d-flex flex-row gap-2 ai-c jc-c transactionStatusCheckItemSecondary" style="margin-left:25px; margin-top:3px; zoom: 0.92;">
								<Button
									text="Approve Transaction"
									icon="outline/user-check"
									iconSize={10}
									iconAlign="left"
									iconClass=""
									kind="primary alt round"
									size="xxs"
									className="t-6"
									onClick={() => {
										$AnnouncementsInterface.approvals.states.transactionID = $PaymentsInterface.transactionResults?.transactionID ?? 0;
										$AnnouncementsInterface.approvals.states.modalOpen = true;
									}}
								/>
							</div>
						{/if}
					{/key} -->
			<!-- </div>
			</div> -->

			<div class="d-flex flex-row gap-2 wfc AlignCenter mt-auto mt-md-3">
				{#if $PaymentsInterface.transactionResults?.sourcewallet}
					<Button
						text="Account Activity"
						kind="default wire"
						icon="outline/activity"
						className="round btn-w2"
						size="xs"
						onClick={() => gotoAdvanced(`/activity`, { id: $PaymentsInterface.transactionResults?.sourcewallet })}
					/>
				{/if}
				{#if $PaymentsInterface.transactionResults?.blockchain}
					<Button
						icon="external-link"
						text="Blockhain Activity"
						kind="default wire"
						className="round btn-w2"
						size="xs"
						onClick={() => window.open($PaymentsInterface.transactionResults?.blockchain, '_blank')}
					/>
				{/if}
			</div>
		{/if}
	</div>
{/if}

<style>
	.transactionStatusCheck {
		min-height: 70px;
		align-content: center;
		justify-content: center;
	}
	.transactionStatusCheckItem {
		position: relative;
		font-size: 11px;
		line-height: 18px;
	}
	:global(.transactionStatusCheckItem > span, .transactionStatusCheckItem > svg) {
		z-index: 2;
		position: relative;
	}
	:global(.transactionStatusCheckItem svg) {
		left: -0.33px;
		position: relative;
	}
	.transactionStatusCheckItem::before {
		content: '';
		display: block;
		position: absolute;
		top: 14px;
		left: 6px;
		width: 1px;
		height: 11px;
		background-color: var(--bg-default-hover);
		z-index: 1;
	}

	.transactionStatusCheckItemSecondary::after {
		width: 32px;
		height: 27px;
		content: '';
		position: absolute;
		left: 7px;
		top: 5px;
		border-left: 1px solid var(--bg-default-hover);
		border-bottom: 1px solid var(--bg-default-hover);
		border-radius: 6px;
		clip-path: inset(10px 15px 0 0);
		z-index: 1;
	}

	.txid::before {
		height: 18px;
	}
	.transactionStatusCheckItem:last-child::before {
		display: none;
	}
	#destinationBox {
		width: 100%;
	}
	#successMessage {
		max-width: 550px;
		width: 100%;
	}
</style>
