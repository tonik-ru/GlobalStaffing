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
		// Prevent concurrent polling
		if (isPolling) return;
		
		try {
			isPolling = true;
			
			if (!$PaymentsInterface.transactionResults?.transactionID && storage.get('$PaymentsInterface')) {
				$PaymentsInterface = JSON.parse(storage.get('$PaymentsInterface') ?? '{}');
			}
			
			if ($PaymentsInterface.transactionResults?.transactionID) {
				const _txDetails = await getTransactionDetails($PaymentsInterface.transactionResults.transactionID, {cache: true, cacheMaxAgeSeconds:10});
				txDetails = _txDetails.transactions?.[0] ?? undefined;
				console.log(txDetails);
				
				// Schedule next poll only if transaction is not complete or cancelled
				if (txDetails?.confirmStatus !== eTransactionStatus.Complete && 
					txDetails?.confirmStatus !== eTransactionStatus.Cancelled) {
					
					// Clear any existing timeout to prevent duplicate polling
					if (pollingTimeout) {
						clearTimeout(pollingTimeout);
					}
					
					// Schedule next poll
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
			console.error("Error polling transaction details:", error);
			isPolling = false;
			
			// Retry on error after delay
			if (pollingTimeout) {
				clearTimeout(pollingTimeout);
			}
			pollingTimeout = setTimeout(() => {
				transactionDetails();
			}, 10000);
		}
	}

	$: findMatchApproval = () => {
		let approvalAvailable = false;
		const combineApprovals = [...$AnnouncementsInterface.approvals.data, ...$AnnouncementsInterface.mpcSignatures.data];
		if (combineApprovals.length && combineApprovals.find((i) => i.transactionID == $PaymentsInterface.transactionResults?.transactionID)) {
			approvalAvailable = true;
		}
		console.log('%csrclibcomponentsPaymentsWizard.svelte:147 approvalAvailable', 'color: #007acc;', approvalAvailable);
		return approvalAvailable;
	};
</script>

{#if isMounted}
	<div class="d-flex flex-column gap-4 jc-c">

		<div class="d-flex flex-column gap-3 AlignCenter">
			<SvgIcon icon="/nopack/animated-success" size={70} className="AlignCenter" />
			<h5 class="m-0 p-0">Transfer Successful</h5>
		</div>
		
		{#if $PaymentsInterface.transactionResults}
			<div id="destinationBox" class="d-flex flex-row b-1 p-4 b-r gap-3 AlignCenter ai-s jc-between">
				{#if $PaymentsInterface.ui.wizardType === 0}
					{#if $PaymentsInterface.transactionResults._toAccount}
						<div class="d-flex flex-column text-start">
							<Label text="Destination Wallet" className="p-0 m-0" />
							<span class="fs100 t-6 db w100 lh-sm ">{$PaymentsInterface.transactionResults._toAccount.displayNameDashboard}</span>
							{#if $PaymentsInterface.transactionResults._toAccount.address}
								<span class="fs85 t-6 db w100 lh-sm "><WalletAddress shorten address={$PaymentsInterface.transactionResults._toAccount.address} coinCode={$PaymentsInterface.transactionResults.toCoin.coinCode} network={$PaymentsInterface.transactionResults.toCoin.network} /></span>
							{/if}
						</div>
					
						{#if $PaymentsInterface.estimate}
							<div class="d-flex flex-column jc-s ai-e">
								<span class="fs110 t-6 lh-sm">{FormatString.Currency($PaymentsInterface.estimate.toAmount, {forceCrypto: true, currency: $PaymentsInterface.transactionResults.toCoin.coinCode})}</span>
								<span class="fs90 t-6 lh-sm">~{FormatString.Currency($PaymentsInterface.estimate.toAmountFiat)}</span>
								<span class="fs85 lh-1 mt-1">Fees: ~{FormatString.Currency($PaymentsInterface.estimate.fromFeesFiat)}</span>
							</div>
						{/if}
					{/if}
				{:else}
					{#if $PaymentsInterface.transactionResults?.profile}
						<div class="d-flex flex-column text-start">
							<Label text="Recipient Information" className="p-0 m-0" />
							<span class="fs100 t-6 db w100 lh-sm ">{$PaymentsInterface.recipient?.name}</span>
							{#if $PaymentsInterface.ui.settings.isSpritz}
								<span class="fs85 t-6 db w100 text-start">{$PaymentsInterface.transaction?._profile?.name}</span>
								<span class="fs70 t-4 db w100 text-start">{$PaymentsInterface.transaction?._profile?.description}</span>
							{:else if $PaymentsInterface.transactionResults?.toAddress}
								<span class="fs85 t-6 db w100 lh-sm ">{$PaymentsInterface.transactionResults?.toAddress}</span>
							{/if}
						</div>
						{#if $PaymentsInterface.estimate}
							<div class="d-flex flex-column jc-s ai-e">
								<span class="fs110 t-6 lh-sm">{FormatString.Currency($PaymentsInterface.estimate.toAmount, {forceCrypto: true, currency: $PaymentsInterface.transactionResults.toCoin.coinCode})}</span>
								<span class="fs90 t-6 lh-sm">~{FormatString.Currency($PaymentsInterface.estimate.toAmountFiat)}</span>
								<span class="fs85 lh-1 mt-1">Fees: ~{FormatString.Currency($PaymentsInterface.estimate.fromFeesFiat)}</span>
							</div>
						{/if}
					{/if}
				{/if}
			</div>	
		{/if}

		

		{#if txDetails?.id}
			<div class="transactionStatusCheck d-flex flex-column mx-auto gap-2 mt-3">
				<div class="transactionStatusCheckItem txid d-flex flex-row gap-2 ai-s jc-cs t-5 ">
					<SvgIcon icon="check-circle-green" size={14} />
					<span class="d-flex flex-column lh-sm">
						Transaction Initiated
						<span class="fs90 lh-1">ID: {txDetails.id}</span>
					</span>
					
				</div>

				<div class="transactionStatusCheckItem d-flex flex-column ai-s jc-c t-5 ">
					<TransactionStatus transaction={txDetails} iconSize={14} />

					{#key $AnnouncementsInterface.approvals.states.key}
						{#if findMatchApproval()}
							<div class="d-flex flex-row gap-2 ai-c jc-c transactionStatusCheckItemSecondary" style="margin-left:25px; margin-top:3px; zoom: 0.92;">
								<Button text="Approve Transaction" icon="outline/user-check" iconSize={10} iconAlign="left" iconClass=""  kind="primary alt round" size="xxs" className="t-6"  onClick={() => {
									$AnnouncementsInterface.approvals.states.transactionID = $PaymentsInterface.transactionResults?.transactionID ?? 0;
									$AnnouncementsInterface.approvals.states.modalOpen = true;
								}} />
							</div>
						{/if}
					{/key}
				</div>
			</div>

			

			<div class="d-flex flex-row gap-2 wfc AlignCenter  mt-3">
				{#if $PaymentsInterface.transactionResults?.sourcewallet}
				<Button
					text="Account Activity"
					kind="default"
					className="round btn-w2"
					size="xs"
					onClick={() => gotoAdvanced(`/activity`, { id: $PaymentsInterface.transactionResults?.sourcewallet })}
					/>
				{/if}
				{#if $PaymentsInterface.transactionResults?.blockchain}
					<Button
						text="Blockhain Activity"
						kind="default"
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
	.transactionStatusCheck {min-height: 70px; align-content: center; justify-content: center;}
    .transactionStatusCheckItem {position: relative; font-size: 11px; line-height: 18px}
    :global(.transactionStatusCheckItem > span, .transactionStatusCheckItem > svg) {z-index: 2; position: relative;}
	:global(.transactionStatusCheckItem svg) {left:-0.33px; position: relative;}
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
		height:18px;
	}
    .transactionStatusCheckItem:last-child::before {display: none;}
	#destinationBox {
		max-width: 480px;
		width: 100%;
	}

</style>