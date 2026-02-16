<script lang="ts">
	import { eTransactionStatus } from '$lib/services/misc/types';
	import { onMount, onDestroy, afterUpdate } from 'svelte';
	import Button from '$elements/Button.svelte';
	import { PaymentsStore, eWizardType } from '../services';
	import { FormatString } from '$lib/services/utilities/format';
	import { deleteParam, getParam, gotoAdvanced } from '$lib/services/utilities/urls';
	import { cancelTransaction, getTransactionDetails } from '$components/Transactions/services';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import WalletAddress from '$elements/WalletAddress.svelte';
	import TransactionStatus from '$components/Transactions/elements/TransactionStatus.svelte';
	import Storage from '$services/utilities/storage';
	import { AnnouncementsInterface } from '$lib/components/Header/services';
	import { device } from '$lib/services/utilities/general';
	import { fly } from 'svelte/transition';
	import ApprovalTicket from '$components/Header/elements/ApprovalTicket.svelte';
	import { beforeNavigate, goto } from '$app/navigation';
	import Link from '$components/elements/Link.svelte';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	import Clipboard from '$components/elements/Clipboard.svelte';
	import { Transactions as DashboardTransactions } from '$components/Dashboard/services';
	import { Transactions as TransactionsService } from '$components/Transactions/services';
	import { onNavigate } from '$app/navigation';

	let isMounted = false;
	const storage = new Storage();
	const dashboardTransactions = new DashboardTransactions();
	const transactionsService = new TransactionsService();
	let pollingTimeout: ReturnType<typeof setTimeout> | null = null;
	let isPolling = false;
	let urlTXID = 0;

	onMount(() => {
		urlTXID = getParam('id');
		deleteParam('id', true);
		if (urlTXID) {
			urlTXID = Number(urlTXID) || 0;
		}
		isMounted = true;
		transactionDetails();
	});

	onDestroy(async () => {
		destroy();
	});
	const destroy = () => {
		isPolling = false;
		isMounted = false;
		if (pollingTimeout) {
			clearTimeout(pollingTimeout);
		}
		pollingTimeout = null;
	};

	beforeNavigate(async () => {
		destroy();
	});

	let txDetails = undefined as Transactions.iTransactionView1 | undefined;

	const transactionDetails = async () => {
		if (isPolling) return;
		try {
			isPolling = true;
			if (!urlTXID) {
				if (!$PaymentsStore.transactionResults?.transactionID && storage.get('$PaymentsStore')) {
					$PaymentsStore = JSON.parse(storage.get('$PaymentsStore') ?? '{}');
				}
			}
			if (urlTXID && $PaymentsStore.transactionResults?.transactionID !== urlTXID) {
				return goto('/');
			}
			if (urlTXID || $PaymentsStore.transactionResults?.transactionID) {
				const _txDetails = await getTransactionDetails(urlTXID || $PaymentsStore?.transactionResults?.transactionID || 0, { cache: true, cacheMaxAgeSeconds: 8 });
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
						if (isPolling) {
							isPolling = false;
							transactionDetails();
						}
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
		const matched = combineApprovals.find((i) => i.transactionID === $PaymentsStore.transactionResults?.transactionID || i.transactionID === urlTXID);
		if (combineApprovals.length && matched) {
			approvalAvailable = true;
			approval = matched;
		}
		console.log('%csrclibcomponentsPaymentsWizard.svelte:147 approvalAvailable', 'color: #007acc;', approvalAvailable);
		return approvalAvailable;
	};

	const handleCancelTransaction = async () => {
		const id = urlTXID || $PaymentsStore.transactionResults?.transactionID;
		if (!id) return;
		await cancelTransaction(id);
		await transactionDetails();
	};

	const handleExpediteTransaction = async () => {
		const id = urlTXID || $PaymentsStore.transactionResults?.transactionID;
		if (!id) return;
		await dashboardTransactions.expediteTransaction(id);
		await transactionDetails();
	};

	const handleChangeSlippage = async () => {
		const id = urlTXID || $PaymentsStore.transactionResults?.transactionID;
		if (!id) return;
		await transactionsService.initChangeSlippage();
	};
</script>

{#if isMounted}
	<div id="successMessage" class="flex w-full! flex-1 flex-col justify-start gap-6 pt-3 md:flex-none md:justify-center md:pt-0">
		<div class="mb-0 flex flex-col items-center justify-start gap-6 md:mb-4 md:flex-row">
			<div class="flex w-full! flex-col items-center justify-between gap-1 md:flex-row">
				<div class="flex flex-col items-center justify-center gap-1 md:items-start">
					<span class="fs120 t-6 lh-1 m-0 p-0">Transfer Initiated</span>
					{#if txDetails?.id}
						<span class="fs85 lh-1 t-5">Transaction ID {txDetails.id ?? ''}</span>
					{:else}
						<span class="fs85 lh-1 t-5">Preparing Transaction</span>
					{/if}
				</div>

				<span class="fs80 t-6 mt-3 md:mt-0">
					<span class="fs85 t-4 lh-md db text-center md:text-right">Transaction Status</span>
					{#if txDetails?.id}
						<TransactionStatus transaction={txDetails} iconSize={14} className="justify-center md:justify-end" strongVisuals />
					{:else}
						<TransactionStatus transaction={txDetails} iconSize={14} className="justify-center md:justify-end" strongVisuals />
					{/if}
				</span>
			</div>
		</div>

		{#if $PaymentsStore.transactionResults}
			<div class="bg-frame b-r ss b-1 flex w-full! p-0">
				{#if $PaymentsStore.ui.wizardType === 0}
					{#if $PaymentsStore.transactionResults._toAccount}
						<table class="confirmTable fs90 w-full!">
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
							{#if $device.desktop}
								<tr>
									<td class="text-muted">Transaction ID:</td>
									<td>
										{txDetails?.id ?? ''}
										{#if txDetails?.id}
											<Clipboard clipboard={String(txDetails?.id)} />
										{/if}
									</td>
								</tr>
							{/if}
							{#if $PaymentsStore.estimate}
								<tr>
									<td class="text-neutral"> Amount</td>
									<td class="t-6">
										<span class=" t-6 flex flex-row items-center justify-start gap-1">
											{FormatString.Currency($PaymentsStore.estimate.toAmount, { forceCrypto: true, currency: $PaymentsStore.transactionResults.toCoin.coinCode, showCurrency: false })}
											<SvgIcon coinCode={$PaymentsStore.transactionResults.toCoin.coinCode} size={14} />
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
											<span class="flex flex-row items-center gap-1">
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
					<table class="confirmTable fs90 w-full!">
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
									<span class="fs70 t-4 db w-full! text-left">{$PaymentsStore.transaction?._profile?.description}</span>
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
									<span class="fs85 t-6 db lh-sm w-full!">{$PaymentsStore.transactionResults.profile.toAddress}</span>
								</td>
							</tr>
						{/if}
						{#if $device.desktop}
							<tr>
								<td class="text-muted">Transaction ID:</td>
								<td>
									{txDetails?.id ?? ''}
									{#if txDetails?.id}
										<Clipboard clipboard={String(txDetails?.id)} />
									{/if}
								</td>
							</tr>
						{/if}

						{#if $PaymentsStore.estimate}
							{#if $PaymentsStore.transactionResults?.profile}
								<tr>
									<td class="text-neutral">Amount</td>
									<td class="t-6">
										<span class=" t-6 flex flex-row items-center justify-start gap-1">
											{FormatString.Currency($PaymentsStore.estimate.toAmount, {
												forceCrypto: true,
												currency: $PaymentsStore.transactionResults.profile.toCoinCode,
												showCurrency: false
											})}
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
										<span class="flex flex-row items-center gap-1">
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
			</div>

			{#if txDetails?.id}
				<div class="flex w-full! flex-row items-center justify-start gap-2">
					{#if txDetails?.allowCancel && txDetails?.confirmStatus !== eTransactionStatus.Cancelled}
						<Button text="Cancel Transaction" kind="default" size="xxs" className="fs80 t-6 px-2" onClick={handleCancelTransaction} />
					{/if}
					{#if txDetails?.allowExpedite}
						<Button text="Expedite Transaction" kind="default" size="xxs" className="fs80 t-6 px-2" onClick={handleExpediteTransaction} />
					{/if}
					{#if txDetails?.allowSlippage}
						<Button text="Change Slippage" kind="default" size="xxs" className="fs80 t-6 px-2" onClick={handleChangeSlippage} />
					{/if}
				</div>
			{/if}
		{/if}

		{#key $AnnouncementsInterface.approvals.states.key}
			{#if findMatchApproval()}
				<div in:fly={{ y: -50 }} class="relative flex flex-col {$device.desktop ? '' : 'fs80'} mt-3" style="padding:2px">
					<span
						class="fs85 t-6 lh-md b-r AlignCenter bbl0 bbr0 ss flex w-full! flex-row items-center justify-center gap-2 px-2"
						style="position: relative; margin-bottom:-2px; padding-top:3px; padding-bottom:5px;"
					>
						<SvgIcon icon="outline/user-check" size={12} className="relative" />
						New Pending Approval
					</span>
					<ApprovalTicket {approval} size="sm" className="w-full! p-2 md:p-6 z2 b-0 bg-blur shadow-ticket" approveButtonType="primary alt" />
					<div class="z1 b b-r absolute top-0 left-0 !h-full w-full! overflow-hidden">
						<CanvasBlobBackground width="100%" height={125} fadeOutBottom />
					</div>
				</div>
			{/if}
		{/key}

		<div class="mt-3 flex w-full! flex-col items-center justify-center gap-6 md:gap-2 {!$device.desktop ? 'pb-24' : ''}">
			<Button
				text="Make Another Transaction"
				iconSize={12}
				iconAlign="left"
				iconClass="me-4"
				kind="primary light round"
				size={$device.desktop ? 'md' : 'xl'}
				className="btn-w2 {!$device.desktop ? 'w-full!' : 'w-auto'}"
				onClick={() => gotoAdvanced('/payments', { type: $PaymentsStore.ui.wizardType === eWizardType.Transfer ? 'transfer' : $PaymentsStore.ui.wizardType === eWizardType.Pay ? 'pay' : 'invoice' })}
			/>
			{#if $device.desktop}
				<Button text="Close" iconSize={12} iconAlign="left" iconClass="me-4" kind="default round" size="sm" className="btn-w2" onClick={() => goto('/')} />
			{/if}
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
