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
	import { goto } from '$app/navigation';
	import Link from '$components/elements/Link.svelte';
	import { InvestmentsTransactionStore } from './services';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';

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
		if (pollingTimeout) {
			clearTimeout(pollingTimeout);
			pollingTimeout = null;
		}
	});

	const transactionDetails = async () => {
		if (isPolling) return;
		try {
			isPolling = true;
			// if (!$PaymentsStore.transactionResults?.transactionID && storage.get('$PaymentsStore')) {
			// 	$PaymentsStore = JSON.parse(storage.get('$PaymentsStore') ?? '{}');
			// }
			if (txID) {
				const _txDetails = await getTransactionDetails(txID, { cache: true, cacheMaxAgeSeconds: 8 });
				txDetails = _txDetails?.transactions?.[0] ?? undefined;
				console.log(txDetails);
				if (!txDetails) {
					// gotoAdvanced('/payments');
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
		if (combineApprovals.length && combineApprovals.find((i) => i.transactionID == txID)) {
			approvalAvailable = true;
			approval = combineApprovals.find((i) => i.transactionID == txID) as ServerAPI.Transactions.processTransactionSignatureResponse;
		}
		console.log('%csrclibcomponentsPaymentsWizard.svelte:147 approvalAvailable', 'color: #007acc;', approvalAvailable);
		return approvalAvailable;
	};

	$: fundingWallet = txDetails?.fromAddress ?? '';
	$: if (txDetails?.fromAddress?.includes('invest:')) {
		fundingWallet = txDetails?.toAddress ?? '';
	}
</script>

<div id="successMessage" class="d-flex flex-column gap-4 justify-content-start justify-content-md-center w100 flex-1 flex-md-0">
	{#if isMounted}
		{#if txDetails?.id}
			<div class="d-flex flex-column flex-md-row jc-s ai-c gap-3 mb-0 mb-md-3">
				<SvgIcon icon="/nopack/animated-success" size={$device.desktop ? 40 : 70} className="" />
				<div class="d-flex flex-column flex-md-row gap-1 jc-between ai-c w100">
					<div class="d-flex flex-column gap-1 jc-c align-items-center align-items-md-start">
						<span class="m-0 p-0 fs120 t-6 lh-1">Transfer Initiated</span>
						{#if txDetails?.id}
							<span class="fs85 lh-1 t-5">Transaction ID {txDetails.id}</span>
						{:else}
							<span class="fs85 lh-1 t-5">Preparing Transaction</span>
						{/if}
					</div>

					<span class="fs80 t-6 mt-3 mt-md-0">
						<span class="fs85 t-4 lh-md mb-1 db text-center text-md-end">Transaction Status</span>
						{#if txDetails?.id}
							<TransactionStatus transaction={txDetails} iconSize={14} className="justify-content-center justify-content-md-end" />
						{:else}
							<TransactionStatus transaction={txDetails} iconSize={14} className="justify-content-center justify-content-md-end" />
						{/if}
					</span>
				</div>
			</div>

			<div class="d-flex w100 bg-frame p-0 b-r ss b-1 w100">
				<table class="w100 confirmTable fs90">
					<tr>
						<td class="text-neutral">Transaction</td>
						<td class="t-6">Investment - {$InvestmentsTransactionStore.investment.newInvestment.type}</td>
					</tr>

					<tr>
						<td class="text-neutral">Funding Wallet</td>
						<td class="t-6">
							<WalletAddress shorten address={fundingWallet} coinCode={txDetails?.Account?.coins?.[0]?.coinCode ?? ''} network={txDetails?.Account?.coins?.[0]?.network ?? ''} />
						</td>
					</tr>

					<tr>
						<td class="text-neutral">Investment Amount</td>
						<td class="t-6">
							<span class=" t-6 d-flex flex-row ai-c jc-s gap-2">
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
									~{FormatString.Currency(txDetails?.fromAmountFiat ?? 0)}
								</span>
							</span>
						</td>
					</tr>

					{#if $InvestmentsTransactionStore.investment.newInvestment.offer}
						<tr>
							<td class="text-neutral">Pool</td>
							<td class="t-6">
								<span class=" t-6 d-flex flex-row ai-c jc-s gap-2">
									{$InvestmentsTransactionStore.investment.newInvestment.offer.name}
								</span>
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Network</td>
							<td class="t-6">
								<span class=" t-6 d-flex flex-row ai-c jc-s gap-2">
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
								<span class=" t-6 d-flex flex-row ai-c jc-s gap-1">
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
								<span class=" t-6">~{FormatString.Currency($PaymentsStore.estimate.toAmountFiat)}</span>
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Fees</td>
							<td class="t-6">
								<span class=" t-6">~{FormatString.Currency($PaymentsStore.estimate.fromFeesFiat)}</span>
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
								<span class=" t-6">~{FormatString.Currency($PaymentsStore.estimate.toAmountFiat)}</span>
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Fees</td>
							<td class="t-6">
								<span class=" t-6">~{FormatString.Currency($PaymentsStore.estimate.fromFeesFiat)}</span>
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
					<div in:fly={{ y: -50 }} class="d-flex flex-column position-relative {$device.desktop ? '' : 'fs80'} mt-3">
						<span
							class="fs85 t-6 lh-md bg-primary-alt px-2 b-r w100 AlignCenter w100 bbl0 bbr0 d-flex flex-row ai-c jc-c gap-2"
							style="position: relative; margin-bottom:-4px; padding-top:3px; padding-bottom:5px;"
						>
							<SvgIcon icon="outline/user-check" size={12} className="p-r" />
							New Pending Approval
						</span>
						<ApprovalTicket {approval} size="sm" className="w100 p-2 p-md-4 z2 b-primary-alt" approveButtonType="primary alt" />
					</div>
				{/if}
			{/key}

			<div class="d-flex flex-column gap-3 gap-md-2 ai-c jc-c w100 mt-3">
				<!-- <Button
					text="Make Another Investment"
					iconSize={12}
					iconAlign="left"
					iconClass="me-4"
					kind="primary light round"
					size={$device.desktop ? 'md' : 'xl'}
					className="btn-w2 {!$device.desktop ? 'w100' : 'w-auto'}"
					onClick={() => goto('/investments/new')}
				/> -->
				<Button text="Close" iconSize={12} iconAlign="left" iconClass="me-4" kind="default round" size="sm" className="btn-w2" onClick={() => goto('/investments')} />
			</div>
		{:else}
			<div class="d-flex flex-column gap-1 ai-c jc-c w100 mt-3">
				<span class="fs110 t-6 mb-2">Transaction Not Found</span>
				<span class="fs90 t-4">Transaction ID {txID ? txID : ''} does not exist, or has been cancelled.</span>
				<span class="fs90 t-4 mb-4">If you believe this is an error, please contact support.</span>
				<Button text="Close" iconSize={12} iconAlign="left" iconClass="me-4" kind="primary round" size="sm" className="btn-w2" onClick={() => goto('/investments')} />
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
