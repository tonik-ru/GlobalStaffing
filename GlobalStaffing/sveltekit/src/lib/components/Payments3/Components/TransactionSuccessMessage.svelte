<script lang="ts">
	import { eTransactionStatus } from '$lib/services/misc/types';
	import { onMount, onDestroy } from 'svelte';
	import Button from '$elements/Button.svelte';
	import { PaymentsStore, eWizardType } from '../services';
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
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';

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
			if (!$PaymentsStore.transactionResults?.transactionID && storage.get('$PaymentsStore')) {
				$PaymentsStore = JSON.parse(storage.get('$PaymentsStore') ?? '{}');
			}
			if ($PaymentsStore.transactionResults?.transactionID) {
				const _txDetails = await getTransactionDetails($PaymentsStore.transactionResults.transactionID, { cache: true, cacheMaxAgeSeconds: 8 });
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
		if (combineApprovals.length && combineApprovals.find((i) => i.transactionID == $PaymentsStore.transactionResults?.transactionID)) {
			approvalAvailable = true;
			approval = combineApprovals.find((i) => i.transactionID == $PaymentsStore.transactionResults?.transactionID) as ServerAPI.Transactions.processTransactionSignatureResponse;
		}
		console.log('%csrclibcomponentsPaymentsWizard.svelte:147 approvalAvailable', 'color: #007acc;', approvalAvailable);
		return approvalAvailable;
	};
</script>

{#if isMounted}
	<div id="successMessage" class="d-flex flex-column gap-4 justify-content-start justify-content-md-center w100 flex-1 flex-md-0">
		<div class="d-flex flex-column flex-md-row jc-s ai-c gap-3 mb-0 mb-md-3">
			<!-- <SvgIcon icon="/nopack/animated-success" size={$device.desktop ? 40 : 70} className="" /> -->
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

		{#if $PaymentsStore.transactionResults}
			<div class="d-flex w100 bg-frame p-0 b-r ss b-1 w100">
				{#if $PaymentsStore.ui.wizardType === 0}
					{#if $PaymentsStore.transactionResults._toAccount}
						<!-- <div class="d-flex flex-column text-start">
							<Label text="Destination Wallet" className="p-0 m-0" />
							<span class="fs100 t-6 db w100 lh-sm">{$PaymentsStore.transactionResults._toAccount.displayNameDashboard}</span>
							{#if $PaymentsStore.transactionResults._toAccount.address}
								<span class="fs85 t-6 db w100 lh-sm"
									><WalletAddress
										shorten
										address={$PaymentsStore.transactionResults._toAccount.address}
										coinCode={$PaymentsStore.transactionResults.toCoin.coinCode}
										network={$PaymentsStore.transactionResults.toCoin.network}
									/></span
								>
							{/if}
						</div>

						{#if $PaymentsStore.estimate}
							<div class="d-flex flex-column jc-s ai-e">
								<span class="fs110 t-6 lh-sm nowrap">{FormatString.Currency($PaymentsStore.estimate.toAmount, { forceCrypto: true, currency: $PaymentsStore.transactionResults.toCoin.coinCode })}</span
								>
								<span class="fs90 t-6 lh-sm nowrap">≈{FormatString.Currency($PaymentsStore.estimate.toAmountFiat)}</span>
								<span class="fs85 lh-1 mt-1">Fees: ≈{FormatString.Currency($PaymentsStore.estimate.fromFeesFiat)}</span>
							</div>
						{/if} -->

						<table class="w100 confirmTable fs90">
							<tr>
								<td class="text-neutral">Destination Name</td>
								<td class="t-6">{$PaymentsStore.transactionResults._toAccount.displayNameDashboard}</td>
							</tr>
							<tr>
								<td class="text-neutral"> Destination Wallet </td>
								<td class="t-6">
									<WalletAddress
										shorten
										address={$PaymentsStore.transactionResults._toAccount.address}
										coinCode={$PaymentsStore.transactionResults.toCoin.coinCode}
										network={$PaymentsStore.transactionResults.toCoin.network}
									/>
								</td>
							</tr>
							{#if $PaymentsStore.estimate}
								<tr>
									<td class="text-neutral"> Amount</td>
									<td class="t-6">
										<span class=" t-6 d-flex flex-row ai-c jc-s gap-1">
											{FormatString.Currency($PaymentsStore.estimate.toAmount, { forceCrypto: true, currency: $PaymentsStore.transactionResults.toCoin.coinCode, showCurrency: false })}
											<SvgIcon coinCode={$PaymentsStore.transactionResults.toCoin.coinCode} size={16} />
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
									<td>
										<span class="">≈{FormatString.Currency($PaymentsStore.estimate.toAmountFiat)}</span>
									</td>
								</tr>
								<tr>
									<td class="text-neutral">Fees</td>
									<td>
										<span class="fs85 lh-1 mt-1">Fees: ≈{FormatString.Currency($PaymentsStore.estimate.fromFeesFiat)}</span>
									</td>
								</tr>
								{#if txDetails?.lastError}
									<tr>
										<td class="text-neutral">
											<span class="d-flex flex-row ai-c gap-1">
												{txDetails?.lastErrorSeverity <= 1 ? 'Transaction Note' : 'Transaction Error'}
												{#if txDetails?.lastErrorSeverity > 1}
													<SvgIcon icon="warning-red" size="xxxs" />
												{/if}
											</span>
										</td>
										<td class="fs90">
											<span class="wrap">{txDetails?.lastError ?? ''}</span>
										</td>
									</tr>
								{/if}
							{/if}
						</table>
					{/if}
				{:else if $PaymentsStore.transactionResults?.profile}
					<table class="w100 confirmTable fs90">
						<tr>
							<td class="text-neutral">Recipient</td>
							<td class="t-6">{$PaymentsStore.recipient?.name === 'Generic' ? `Quick Pay - ${$PaymentsStore.transactionResults._profile?.name}` : $PaymentsStore.recipient?.name}</td>
						</tr>
						{#if $PaymentsStore.ui.settings.isSpritz}
							<tr>
								<td class="text-neutral">Destination</td>
								<td>
									<span class="fs85 lh-1 mt-1">{$PaymentsStore.transaction?._profile?.name}</span>
								</td>
							</tr>
							<tr>
								<td class="text-neutral">Description</td>
								<td>
									<span class="fs70 t-4 db w100 text-start">{$PaymentsStore.transaction?._profile?.description}</span>
								</td>
							</tr>
						{:else if $PaymentsStore.transactionResults?.toAddress}
							<tr>
								<td class="text-neutral"> Destination Wallet </td>
								<td class="t-6">
									<WalletAddress
										shorten
										address={$PaymentsStore.transactionResults?.toAddress}
										coinCode={$PaymentsStore.transactionResults.toCoin.coinCode}
										network={$PaymentsStore.transactionResults.toCoin.network}
									/>
								</td>
							</tr>
						{:else if $PaymentsStore.transactionResults?.profile?.toAddress}
							<tr>
								<td class="text-neutral"> Destination Wallet </td>
								<td class="t-6">
									<span class="fs85 t-6 db w100 lh-sm">{$PaymentsStore.transactionResults.profile.toAddress}</span>
								</td>
							</tr>
						{/if}

						{#if $PaymentsStore.estimate}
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
							<!-- {/if} -->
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

							{#if txDetails?.lastError}
								<tr>
									<td class="text-neutral">
										<span class="d-flex flex-row ai-c gap-1">
											{txDetails?.lastErrorSeverity <= 1 ? 'Transaction Note' : 'Transaction Error'}
											{#if txDetails?.lastErrorSeverity > 1}
												<SvgIcon icon="warning-red" size="xxxs" />
											{/if}
										</span>
									</td>
									<td class="fs90">
										<span class="wrap">{txDetails?.lastError ?? ''}</span>
									</td>
								</tr>
							{/if}
						{/if}
					</table>

					<!-- <div class="d-flex flex-column text-start">
						<Label text="Recipient Information" className="p-0 m-0" />
						<span class="fs100 t-6 db w100 lh-sm">{$PaymentsStore.recipient?.name}</span>
						{#if $PaymentsStore.ui.settings.isSpritz}
							<span class="fs85 t-6 db w100 text-start">{$PaymentsStore.transaction?._profile?.name}</span>
							<span class="fs70 t-4 db w100 text-start">{$PaymentsStore.transaction?._profile?.description}</span>
						{:else if $PaymentsStore.transactionResults?.toAddress}
							<span class="fs85 t-6 db w100 lh-sm">
								<WalletAddress
									shorten
									address={$PaymentsStore.transactionResults?.toAddress}
									coinCode={$PaymentsStore.transactionResults.toCoin.coinCode}
									network={$PaymentsStore.transactionResults.toCoin.network}
								/>
							</span>
						{:else if $PaymentsStore.transactionResults?.profile?.toAddress}
							<span class="fs85 t-6 db w100 lh-sm">{$PaymentsStore.transactionResults.profile.toAddress}</span>
						{/if}
					</div> -->
					<!-- {#if $PaymentsStore.estimate}
						<div class="d-flex flex-column jc-s ai-e">
							{#if $PaymentsStore.transactionResults?.profile}
								<span class="fs110 t-6 lh-sm nowrap"
									>{FormatString.Currency($PaymentsStore.estimate.toAmount, { forceCrypto: true, currency: $PaymentsStore.transactionResults.profile.toCoinCode })}</span
								>
								<span class="fs90 t-6 lh-sm nowrap">≈{FormatString.Currency($PaymentsStore.estimate.toAmountFiat)}</span>
								<span class="fs85 lh-1 mt-1">Fees: ≈{FormatString.Currency($PaymentsStore.estimate.fromFeesFiat)}</span>
							{:else}
								<span class="fs110 t-6 lh-sm nowrap">{FormatString.Currency($PaymentsStore.estimate.toAmount, { forceCrypto: true, currency: $PaymentsStore.transactionResults.toCoin.coinCode })}</span
								>
								<span class="fs90 t-6 lh-sm nowrap">≈{FormatString.Currency($PaymentsStore.estimate.toAmountFiat)}</span>
								<span class="fs85 lh-1 mt-1">Fees: ≈{FormatString.Currency($PaymentsStore.estimate.fromFeesFiat)}</span>
							{/if}
						</div>
					{/if} -->
				{/if}
			</div>
		{/if}

		{#key $AnnouncementsInterface.approvals.states.key}
			{#if findMatchApproval()}
				<div in:fly={{ y: -50 }} class="d-flex flex-column position-relative {$device.desktop ? '' : 'fs80'} mt-3" style="padding:2px">
					<span class="fs85 t-6 lh-md px-2 b-r w100 AlignCenter w100 bbl0 bbr0 d-flex flex-row ai-c jc-c gap-2" style="position: relative; margin-bottom:-2px; padding-top:3px; padding-bottom:5px;">
						<SvgIcon icon="outline/user-check" size={12} className="p-r" />
						New Pending Approval
					</span>
					<ApprovalTicket {approval} size="sm" className="w100 p-2 p-md-4 z2 b-0 bg-blur shadow-ticket" approveButtonType="primary alt" />
					<div class="position-absolute top-0 left-0 w-100 h-100 z1 overflow-hidden b b-r">
						<CanvasBlobBackground width="100%" height={125} fadeOutBottom />
					</div>
				</div>
			{/if}
		{/key}

		<div class="d-flex flex-column gap-3 gap-md-2 ai-c jc-c w100 mt-3">
			<Button
				text="Make Another Transaction"
				iconSize={12}
				iconAlign="left"
				iconClass="me-4"
				kind="primary light round"
				size={$device.desktop ? 'md' : 'xl'}
				className="btn-w2 {!$device.desktop ? 'w100' : 'w-auto'}"
				onClick={() => gotoAdvanced('/payments', { type: $PaymentsStore.ui.wizardType === eWizardType.Transfer ? 'transfer' : $PaymentsStore.ui.wizardType === eWizardType.Pay ? 'pay' : 'invoice' })}
			/>
			<Button text="Close" iconSize={12} iconAlign="left" iconClass="me-4" kind="default round" size="sm" className="btn-w2" onClick={() => goto('/')} />
		</div>
	</div>
{/if}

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
