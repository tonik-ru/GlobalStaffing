<script lang="ts">
	import { eTransactionStatus } from '$lib/services/misc/types';
	import { onMount, onDestroy } from 'svelte';
	import Label from '$elements/Label.svelte';
	import Button from '$elements/Button.svelte';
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
	import { goto, beforeNavigate } from '$app/navigation';
	import Link from '$components/elements/Link.svelte';
	import { InvestmentsTransactionStore } from './services';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	export let txID: number = 0;

	let isMounted = false;
	const storage = new Storage();
	let pollingTimeout: ReturnType<typeof setTimeout> | null = null;
	let isPolling = false;
	let txDetails = undefined as Transactions.iTransactionView1 | undefined;

	onMount(async () => {
		const _txDetails = await getTransactionDetails(txID, { cache: true, cacheMaxAgeSeconds: 8 });
		txDetails = _txDetails?.transactions?.[0] ?? undefined;
		isMounted = true;
		await transactionDetails();
	});

	onDestroy(() => {
		destroy();
	});

	beforeNavigate(async () => {
		destroy();
	});

	const destroy = () => {
		isPolling = false;
		isMounted = false;
		if (pollingTimeout) {
			clearTimeout(pollingTimeout);
			pollingTimeout = null;
		}
	};
	const transactionDetails = async () => {
		if (isPolling) return;
		try {
			isPolling = true;
			if (txID) {
				const _txDetails = await getTransactionDetails(txID, { cache: true, cacheMaxAgeSeconds: 8 });
				txDetails = _txDetails?.transactions?.[0] ?? undefined;
				console.log(txDetails);
				if (!txDetails) {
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
		const matched = combineApprovals.find((i) => i.transactionID == txID);
		if (combineApprovals.length && matched) {
			approvalAvailable = true;
			approval = matched;
		}
		console.log('%csrclibcomponentsPaymentsWizard.svelte:147 approvalAvailable', 'color: #007acc;', approvalAvailable);
		return approvalAvailable;
	};

	$: fundingWallet = txDetails?.fromAddress ?? '';
	$: if (txDetails?.fromAddress?.includes('invest:')) {
		fundingWallet = txDetails?.toAddress ?? '';
	}
</script>

<div id="successMessage" class="md:justify-center !w-full md:flex-none flex flex-1 flex-col justify-start gap-6">
	{#if isMounted}
		{#if txDetails?.id}
			<div class="md:mb-4 mb-0 flex flex-col items-center justify-start gap-6 md:flex-row">
				<!-- <SvgIcon icon="/nopack/animated-success" size={$device.desktop ? 40 : 70} className="" /> -->
				<div class="!w-full flex flex-col items-center justify-between gap-1 md:flex-row">
					<div class="md:items-start flex flex-col items-center justify-center gap-1">
						<span class="fs120 t-6 lh-1 m-0 p-0">Transfer Initiated</span>
						{#if txDetails?.id}
							<span class="fs85 lh-1 t-5">Transaction ID {txDetails.id ?? ''}</span>
						{:else}
							<span class="fs85 lh-1 t-5">Preparing Transaction</span>
						{/if}
					</div>

					<span class="fs80 t-6 md:mt-0 mt-3">
						<span class="fs85 t-4 lh-md db md:text-right mb-1 text-center">Transaction Status</span>
						{#if txDetails?.id}
							<TransactionStatus transaction={txDetails} iconSize={14} className="justify-center md:justify-end" />
						{:else}
							<TransactionStatus transaction={txDetails} iconSize={14} className="justify-center md:justify-end" />
						{/if}
					</span>
				</div>
			</div>

			<div class="!w-full bg-frame b-r ss b-1 !w-full flex p-0">
				<table class="!w-full confirmTable fs90">
					<tr>
						<td class="text-neutral">Transaction Type</td>
						<td class="t-6">Stake</td>
					</tr>

					<tr>
						<td class="text-neutral">Funding Wallet</td>
						<td class="t-6">
							<WalletAddress shorten address={fundingWallet} coinCode={txDetails?.Account?.coins?.[0]?.coinCode ?? ''} network={txDetails?.Account?.coins?.[0]?.network ?? ''} />
						</td>
					</tr>

					<tr>
						<td class="text-neutral">Stake Amount</td>
						<td class="t-6">
							<span class=" t-6 flex flex-row items-center justify-start gap-2">
								<span>
									{#if txDetails?.fromAmount === -100}
										Close Position
									{:else if txDetails?.fromAmount < 0}
										Withdraw {Math.abs(txDetails?.fromAmount)}%
									{:else}
										{FormatString.Currency(txDetails?.fromAmount, { forceCrypto: true, currency: txDetails?.fromCoinCode ?? '' })}
									{/if}
								</span>
								<span class="text-neutral fs90 t-4">
									≈{FormatString.Currency(txDetails?.fromAmountFiat ?? 0)}
								</span>
							</span>
						</td>
					</tr>

					{#if $InvestmentsTransactionStore.investment.newInvestment.offer}
						<tr>
							<td class="text-neutral">Pool</td>
							<td class="t-6">
								<span class=" t-6 flex flex-row items-center justify-start gap-2">
									{$InvestmentsTransactionStore.investment.newInvestment.offer.name}
								</span>
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Network</td>
							<td class="t-6">
								<span class=" t-6 flex flex-row items-center justify-start gap-2">
									{$InvestmentsTransactionStore.investment.newInvestment.offer.network}
								</span>
							</td>
						</tr>
					{/if}

					<!-- {#if $PaymentsStore.estimate}
					{#if $PaymentsStore.transactionResults?.profile}
						<tr>
							<td class="text-neutral">Amount</td>
							<td class="t-6">
								<span class=" t-6 flex flex-row items-center justify-start gap-1">
									{FormatString.Currency($PaymentsStore.estimate.toAmount, { forceCrypto: true, currency: $PaymentsStore.transactionResults.profile.toCoinCode, showCurrency: false })}
									<SvgIcon coinCode={$PaymentsStore.transactionResults.profile.toCoinCode} size={16} />
								</span>
							</td>
						</tr>

						<tr>
							<td class="text-neutral">Network</td>
							<td class="t-6">
								<span class=" t-6">{$PaymentsStore.transactionResults.toCoin.network}</span>
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Fiat Value</td>
							<td class="t-6">
								<span class=" t-6">≈{FormatString.Currency($PaymentsStore.estimate.toAmountFiat)}</span>
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Fees</td>
							<td class="t-6">
								<span class=" t-6">≈{FormatString.Currency($PaymentsStore.estimate.fromFeesFiat)}</span>
							</td>
						</tr>
					{:else}
						<tr>
							<td class="text-neutral">Transaction Amount</td>
							<td class="t-6">
								<span class=" t-6">{FormatString.Currency($PaymentsStore.estimate.toAmount, { forceCrypto: true, currency: $PaymentsStore.transactionResults.toCoin.coinCode })}</span>
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Fiat Value</td>
							<td class="t-6">
								<span class=" t-6">≈{FormatString.Currency($PaymentsStore.estimate.toAmountFiat)}</span>
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Fees</td>
							<td class="t-6">
								<span class=" t-6">≈{FormatString.Currency($PaymentsStore.estimate.fromFeesFiat)}</span>
							</td>
						</tr>
					{/if}

					<tr>
						<td class="text-neutral">Txid</td>
						<td class="t-6 wb-all">
							{#if txDetails?.txID}
								{#if !txDetails?.txBlockchainURL}
									<a href={txDetails?.txBlockchainURL} target="_blank">{txDetails?.txID}</a>
								{:else}
									{txDetails?.txID}
								{/if}
							{:else}
								N/A
							{/if}
						</td>
					</tr>
					<tr>
						<td class="text-neutral">Account Activity</td>
						<td class="t-6"><Link text="View Activity" href={`/activity?id=${$PaymentsStore.transactionResults?.sourcewallet}`} /></td>
					</tr>
					{#if $PaymentsStore.transactionResults?.blockchain}
						<tr>
							<td class="text-neutral">Blockhain Explorer</td>
							<td class="t-6"><Link icon="external-link" iconAlign="right" iconSize={12} target="_blank" text="Go to Explorer" href={$PaymentsStore.transactionResults?.blockchain} /></td>
						</tr>
					{/if}
				{/if} -->
				</table>
			</div>

			{#key $AnnouncementsInterface.approvals.states.key}
				{#if findMatchApproval()}
					<div in:fly={{ y: -50 }} class="relative flex flex-col {$device.desktop ? '' : 'fs80'} mt-3" style="padding:2px">
						<span
							class="fs85 t-6 lh-md b-r !w-full AlignCenter !w-full bbl0 bbr0 flex flex-row items-center justify-center gap-2 px-2"
							style="position: relative; margin-bottom:-2px; padding-top:3px; padding-bottom:5px;"
						>
							<SvgIcon icon="outline/user-check" size={12} className="relative" />
							New Pending Approval
						</span>
						<ApprovalTicket {approval} size="sm" className="!w-full p-2 md:p-6 z2 b-0 bg-blur shadow-ticket" approveButtonType="primary alt" />
						<div class="z1 b b-r absolute top-0 left-0 !h-full !w-full overflow-hidden">
							<CanvasBlobBackground width="100%" height={125} fadeOutBottom />
						</div>
					</div>
				{/if}
			{/key}

			<div class="!w-full mt-3 flex flex-col items-center justify-center gap-6 md:gap-2">
				<Button text="Close" iconSize={12} iconAlign="left" iconClass="me-4" kind="default round" size="sm" className="btn-w2" onClick={() => goto('/earn')} />
			</div>
		{:else}
			<div class="!w-full mt-3 flex flex-col items-center justify-center gap-1">
				<span class="fs110 t-6 mb-2">Transaction Not Found</span>
				<span class="fs90 t-4">Transaction ID {txID ? txID : ''} does not exist, or has been cancelled.</span>
				<span class="fs90 t-4 mb-4">If you believe this is an error, please contact support.</span>
				<Button text="Close" iconSize={12} iconAlign="left" iconClass="me-4" kind="primary round" size="sm" className="btn-w2" onClick={() => goto('/earn')} />
			</div>
		{/if}
	{:else}
		<ActivityLoader />
	{/if}
</div>

<style>
	.confirmTable tr td {
		padding: 10px 10px;
	}
	.confirmTable tr:not(:last-child) td {
		border-bottom: 1px solid var(--border-color);
	}
	.confirmTable tr td:first-child {
		max-width: 150px;
		width: 150px;
		font-weight: 500;
		font-size: 0.7rem;
	}

	#successMessage {
		max-width: 550px;
		width: 100%;
	}
</style>
