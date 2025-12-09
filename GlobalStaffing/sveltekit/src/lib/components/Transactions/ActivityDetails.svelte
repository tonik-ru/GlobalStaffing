<script lang="ts">
	import { eProfileTypes, eTransactionType, eTransferSpeed, eTransactionStatus, eTransactionErrorSeverity } from '$lib/services/misc/types';
	import { onDestroy, onMount, createEventDispatcher } from 'svelte';
	import { SvgIcon, Button, Context, Table, Note, Input, Link, Label, Progress, Modal, WalletAddress, Slider } from '$lib/services/elements';
	import { FormatString, ticksToTime, cryptoAddressValidator } from '$lib/services/utilities/format';
	import { TransactionDetailsInterface, Transactions, activityDetailsRefresh, TransactionDetailsInterfaceUpdater, cancelMPCSignature } from '$lib/components/Transactions//services';
	import { Transactions as DashboardTransactions, Accounts, AccountsInterface } from '$lib/components/Dashboard/services';
	import { gotoAdvanced, URLParams } from '$lib/services/utilities/urls';
	import { accountsIncludingSub, accounts } from '$lib/services/utilities/stores';
	import TransactionStatus from '$lib/components/Transactions/elements/TransactionStatus.svelte';
	import { device } from '$lib/services/utilities/general';
	import AccountDetails from '$lib/components/Dashboard/AccountDetails.svelte';
	import { Approvals, AnnouncementsInterface } from '../Header/services';
	import { cancelTransaction } from '$lib/components/Transactions/services';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';
	import LineLoader from '$lib/components/loaders/LineLoader.svelte';
	import Text from '$components/elements/Text.svelte';
	import CanvasOrbLoader from '$components/loaders/CanvasOrbLoader.svelte';
	import Clipboard from '$components/elements/Clipboard.svelte';
	import { getTransactionDetails } from '$lib/components/Transactions/services';

	const dispatch = createEventDispatcher();

	const _Transactions = new Transactions();
	const _URLParams = new URLParams();

	let showAccountDetails = false;
	let detailedAccount: iAccountView3 = {} as iAccountView3;
	let returnStatusType: Transactions.returnStatusType;
	let transactionNoteTitle = 'Transaction Note';
	$: transactionNoteType = 'info' as 'danger' | 'warning' | 'info' | 'success' | 'primary';
	// $: statusBorderClass = returnStatusType === 'complete' ? 'b-success b-2' : returnStatusType === 'cancelled' ? 'b-warning b-2' : returnStatusType === 'error' ? 'b-danger b-2' : 'b-0';

	let isMounted = false;
	let refreshTimer: NodeJS.Timeout;

	let isColdTransaction = false;
	// $: awaitingUserMPCSignature = $TransactionDetailsInterface.transaction.confirmStatus === eTransactionStatus.Pending && $TransactionDetailsInterface.transaction.fromAccountID;
	$: if ($TransactionDetailsInterface.transaction.fromAccountID) {
		const fromAccount = $accounts.find((i) => i.id === $TransactionDetailsInterface.transaction.fromAccountID);
		if (fromAccount) {
			console.log('%csrclibcomponentsTransactionsActivityDetails.svelte:34 fromAccount', 'color: #007acc;', fromAccount);
			isColdTransaction = fromAccount.coldStorageID ? true : false;
		}
	}
	$: isInvestment = $TransactionDetailsInterface?.transaction?.toAddress?.includes('invest:') ?? false;

	let approvalsAvailableByTransactionID: number[] = [];

	onMount(async () => {
		handleWarnings();
		isMounted = true;

		if (!$TransactionDetailsInterface.open) {
			_URLParams.deleteTrace('td');
		}

		if (document.visibilityState) {
			document.addEventListener('visibilitychange', handleVisibilityChange, false);
		}
	});

	onDestroy(async () => {
		$TransactionDetailsInterface.open = false;
		document.removeEventListener('visibilitychange', handleVisibilityChange, false);
		clearTimeout(refreshTimer);
	});

	const handleOpen = async () => {
		await handleApprovalsCheck();
	};

	const handleWarnings = () => {
		if ($TransactionDetailsInterface.transaction.lastError) {
			if ($TransactionDetailsInterface.transaction.lastErrorSeverity === eTransactionErrorSeverity.Error) {
				transactionNoteTitle = 'Transaction Error';
				transactionNoteType = 'danger';
			} else if ($TransactionDetailsInterface.transaction.lastErrorSeverity === eTransactionErrorSeverity.Warning) {
				transactionNoteTitle = 'Transaction Warning';
				transactionNoteType = 'warning';
			}
		}
	};

	const handleGetTransactionDetailsRefresh = async (id: number, transaction: Transactions.iTransactionView1) => {
		console.log('request transaction details');
		await activityDetailsRefresh(id, transaction);
		await startTimer(id, transaction);
		handleWarnings();
		await handleApprovalsCheck();
	};

	const startTimer = async (id, transaction: Transactions.iTransactionView1) => {
		clearTimeout(refreshTimer);
		if ($TransactionDetailsInterface.transaction.confirmStatus !== eTransactionStatus.Complete && $TransactionDetailsInterface.transaction.confirmStatus !== eTransactionStatus.Cancelled) {
			refreshTimer = setTimeout(async () => {
				await handleGetTransactionDetailsRefresh(id, transaction);
			}, 1000 * 10);
		}
	};

	function handleVisibilityChange() {
		if ($TransactionDetailsInterface.open && document.visibilityState == 'visible') {
			handleGetTransactionDetailsRefresh($TransactionDetailsInterface.transaction.id, $TransactionDetailsInterface.transaction);
		} else {
			clearTimeout(refreshTimer);
		}
	}

	const accountDetails = (id, findByGroupID = false) => {
		if (findByGroupID) {
			detailedAccount = $accountsIncludingSub.find((i) => i.GroupID === id) as iAccountView3;
		} else {
			detailedAccount = $accountsIncludingSub.find((i) => i.id === id) as iAccountView3;
		}
		showAccountDetails = true;
		$AccountsInterface.objects.details = showAccountDetails;
		$AccountsInterface.objects.detailsData = detailedAccount;
	};

	let dashboardTransactions: DashboardTransactions;

	const processReceipt = async (id: number, groupItems: boolean) => {
		dashboardTransactions = dashboardTransactions ? dashboardTransactions : new DashboardTransactions();
		await dashboardTransactions.getReceipt(id, groupItems);
	};

	let expedited = false;
	const expedite = async (id: number, groupItems: boolean) => {
		dashboardTransactions = dashboardTransactions ? dashboardTransactions : new DashboardTransactions();
		await dashboardTransactions.expediteTransaction($TransactionDetailsInterface.transaction.id);
		expedited = true;
	};

	const transaction_progress = {
		'waiting admin confirmation': 30,
		preparing: 50,
		processing: 70,
		cancelling: 85,
		completing: 90,
		complete: 100
	};

	type TransactionProgressKeys = keyof typeof transaction_progress;

	const handleAddressBook = () => {
		$TransactionDetailsInterface.open = false;
		setTimeout(() => {
			gotoAdvanced('/addressbook');
		}, 150);
	};

	const handleApproval = async (transaction: Transactions.iTransactionView1) => {
		const approvals = new Approvals();
		const getApprovals = await approvals.getApprovals();
		const approval = getApprovals.find((i) => i.transactionID === transaction.id);
		if (approval) {
			await approvals.approve({ approve: true, transactionID: approval.transactionID, approveID: approval.id, action: approval.action, userTriggered: true, approveObject: approval });
			dashboardTransactions = dashboardTransactions ? dashboardTransactions : new DashboardTransactions();
			await dashboardTransactions.dashboardRecentTransactions({ clearCache: true });
		}
	};

	const handleApprovalsCheck = async () => {
		approvalsAvailableByTransactionID = [];
		const _approvals: number[] = $AnnouncementsInterface.approvals.data.map((i) => i.transactionID);
		const _signatures: number[] = $AnnouncementsInterface.mpcSignatures.data.map((i) => i.transactionID);
		approvalsAvailableByTransactionID.push(..._approvals);
		approvalsAvailableByTransactionID.push(..._signatures);
	};
</script>

{#if $TransactionDetailsInterface.open && isMounted}
	<Modal
		bind:open={$TransactionDetailsInterface.open}
		kind="crystal"
		hidePrimaryButton={!$TransactionDetailsInterface.transaction.allowCancel}
		actionText="Cancel Transaction"
		actionKind="danger round"
		closeButtonText="Close"
		mobileBarTitle="Transaction Details"
		onMountURLParameter={{ td: String($TransactionDetailsInterface.transaction.id) }}
		onDestroyURLParameter={{ td: String($TransactionDetailsInterface.transaction.id) }}
		contentClass="mt-0 dmt-0 mmt-0 tmt-0 p0"
		keepOpen={false}
		on:open={async () => {
			dispatch('open');
			await handleOpen();
			await startTimer($TransactionDetailsInterface.transaction.id, $TransactionDetailsInterface.transaction);
		}}
		on:submit={() => cancelTransaction($TransactionDetailsInterface.transaction.id)}
		on:close={() => {
			clearTimeout(refreshTimer);
			dispatch('close');
		}}
	>
		<!-- <div slot="subtitle" class="w100">
			<div class="w100 d-flex flex-column ai-c jc-c position-relative" style="top:-1px">
				<Progress className="trans_p_prog" animated confirmStatus={$TransactionDetailsInterface.transaction.confirmStatus} progress={$TransactionDetailsInterface.transaction.processState} />
			</div>
		</div> -->
		{#if $TransactionDetailsInterface.loading}
			<div class="d-flex flex-column gap-3 p-3 w100">
				<ActivityLoader />
			</div>
		{:else}
			{#key $TransactionDetailsInterfaceUpdater}
				{#if $TransactionDetailsInterface?.transaction?.id}
					<div class="d-flex flex-column gap-3">
						<div class="d-flex flex-column">
							<div class="d-flex flex-row gap-2 w100 jc-c bb-1 b-light px-3 py-2 ai-c">
								{#if $TransactionDetailsInterface.transaction.typeName}
									<span class="fs120 t-6">
										{$TransactionDetailsInterface.transaction.typeName}
									</span>
								{/if}
								<div class="d-flex flex-column ms-auto ai-c">
									{#key $TransactionDetailsInterfaceUpdater}
										{#if $TransactionDetailsInterface.loading}
											<div class="d-flex flex-column ai-c jc-c w100 mt-4 mb-2 mt-lg-0 pb-2 pb-lg-0 maxW50">
												<LineLoader />
											</div>
										{:else}
											<TransactionStatus transaction={$TransactionDetailsInterface.transaction} bind:returnStatusType className="t-6 fs95" strongVisuals>
												<!-- {#if returnStatusType === 'pending'}
													<CanvasOrbLoader className="position-absolute" style="top: -50px; left:-30px; z-index: 0;" opacity={0.3} size={250} speed={50} />
												{/if} -->
											</TransactionStatus>
										{/if}
									{/key}
								</div>
							</div>

							<div class="d-flex flex-column px-3 pt-3 w100">
								<span class="fs150 t-6 mb-1 lh-1">
									{#if $TransactionDetailsInterface.transaction.outgoing || $TransactionDetailsInterface.transaction.type === eTransactionType.Transfer}
										<span class="d-flex flex-row ai-c">
											{#if $TransactionDetailsInterface.transaction.toAmount && $TransactionDetailsInterface.transaction.fromAmount}
												{#if $TransactionDetailsInterface.transaction.fromAmount === -100}
													{$TransactionDetailsInterface.transaction.type !== eTransactionType.Transfer ? '-' : ''}{FormatString.Currency($TransactionDetailsInterface.transaction.fromAmountFiat)}
												{:else}
													{$TransactionDetailsInterface.transaction.type !== eTransactionType.Transfer ? '-' : ''}{FormatString.Currency($TransactionDetailsInterface.transaction.fromAmount, {
														currency: $TransactionDetailsInterface.transaction.fromCoinCode,
														forceCrypto: true,
														showCurrency: false
													})}
													<SvgIcon coinCode={$TransactionDetailsInterface.transaction.fromCoinCode} className="ms-1" />
												{/if}
											{:else if $TransactionDetailsInterface.transaction.toAmountFiat && $TransactionDetailsInterface.transaction.fromAmountFiat}
												{$TransactionDetailsInterface.transaction.type !== eTransactionType.Transfer ? '-' : ''}{FormatString.Currency($TransactionDetailsInterface.transaction.fromAmountFiat)}
											{/if}
										</span>
									{:else if $TransactionDetailsInterface.transaction.toAmount && $TransactionDetailsInterface.transaction.fromAmount}
										<span class="d-flex flex-row ai-c">
											{FormatString.Currency($TransactionDetailsInterface.transaction.toAmount, {
												currency: $TransactionDetailsInterface.transaction.toCoinCode,
												forceCrypto: true,
												showCurrency: false
											})}
											<SvgIcon coinCode={$TransactionDetailsInterface.transaction.toCoinCode} className="ms-1" />
										</span>
									{:else if $TransactionDetailsInterface.transaction.toAmountFiat && $TransactionDetailsInterface.transaction.fromAmountFiat}
										{FormatString.Currency($TransactionDetailsInterface.transaction.toAmountFiat)}
									{/if}
								</span>
								{#if $TransactionDetailsInterface.transaction.toAmount && $TransactionDetailsInterface.transaction.fromAmount}
									<span class="fs90 mb-2 lh-1">
										{#if $TransactionDetailsInterface.transaction.fromAmount === -100}
											DUST ({$TransactionDetailsInterface.transaction.fromCoinCode})
										{:else}
											≈{FormatString.Currency($TransactionDetailsInterface.transaction.toAmountFiat)}
										{/if}
									</span>
								{/if}

								<span class="fs110 t-6 mb-0 mt-2">
									{#if isInvestment}
										<span>Staking</span>
									{:else}
										<span class="">
											{$TransactionDetailsInterface.transaction.outgoing || $TransactionDetailsInterface.transaction.type === eTransactionType.Transfer ? 'To' : 'From'}
										</span>

										{#if $TransactionDetailsInterface.transaction.type === eTransactionType.Transfer}
											<Link
												text={$TransactionDetailsInterface.transaction.description ? $TransactionDetailsInterface.transaction.description : $TransactionDetailsInterface.transaction.name}
												onClick={() =>
													accountDetails(
														$TransactionDetailsInterface.transaction.description ? $TransactionDetailsInterface.transaction.toGroupID : $TransactionDetailsInterface.transaction.id,
														$TransactionDetailsInterface.transaction.description ? true : false
													)}
											/>
										{:else if $TransactionDetailsInterface.transaction.name}
											<Link text={$TransactionDetailsInterface.transaction.name} onClick={handleAddressBook} />
										{:else if $TransactionDetailsInterface.transaction.outgoing}
											<Link text={$TransactionDetailsInterface.transaction.toAddress} href={$TransactionDetailsInterface.transaction.destinationBlockchainURL} target="_blank" />
										{:else}
											<Link text={$TransactionDetailsInterface.transaction.fromAddress} href={$TransactionDetailsInterface.transaction.blockchainURL} target="_blank" />
										{/if}
									{/if}
								</span>

								<span>
									{#if $TransactionDetailsInterface.transaction.outgoing || $TransactionDetailsInterface.transaction.type === eTransactionType.Transfer}
										<WalletAddress
											address={$TransactionDetailsInterface.transaction.toAddress}
											coinCode={$TransactionDetailsInterface.transaction.toCoinCode}
											network={$TransactionDetailsInterface.transaction.network}
											shorten
										/>
									{:else}
										<WalletAddress
											address={$TransactionDetailsInterface.transaction.fromAddress}
											coinCode={$TransactionDetailsInterface.transaction.fromCoinCode}
											network={$TransactionDetailsInterface.transaction.network}
											shorten
										/>
									{/if}
								</span>

								{#if $TransactionDetailsInterface.transaction.notes}
									<Label text="Note" className="mb-0 mt-2" />
									<span class="fs85">{$TransactionDetailsInterface.transaction.notes}</span>
								{/if}
							</div>
						</div>

						<div class="d-flex flex-column px-3 pb-3 w100 gap-3">
							<div class="d-flex flex-column w100">
								<span class="t-6">
									{$TransactionDetailsInterface.transaction.outgoing || $TransactionDetailsInterface.transaction.type === eTransactionType.Transfer ? 'From' : 'To'}
									{#if $TransactionDetailsInterface?.transaction?.Account?.name}
										<Link text={$TransactionDetailsInterface?.transaction?.Account?.name} onClick={() => accountDetails($TransactionDetailsInterface.transaction.Account.id, false)} />
									{:else if $TransactionDetailsInterface.transaction.outgoing || $TransactionDetailsInterface.transaction.type === eTransactionType.Transfer}
										<Link text={$TransactionDetailsInterface.transaction.fromAddress} href={$TransactionDetailsInterface.transaction.blockchainURL} target="_blank" />
									{:else}
										<Link text={$TransactionDetailsInterface.transaction.toAddress} href={$TransactionDetailsInterface.transaction.destinationBlockchainURL} target="_blank" />
									{/if}
								</span>
								<WalletAddress
									address={$TransactionDetailsInterface.transaction.outgoing || $TransactionDetailsInterface.transaction.type === eTransactionType.Transfer
										? $TransactionDetailsInterface.transaction.fromAddress
										: $TransactionDetailsInterface.transaction.toAddress}
									coinCode={$TransactionDetailsInterface.transaction?.Account?.coins[0]?.coinCode}
									network={$TransactionDetailsInterface.transaction?.Account?.coins[0]?.network}
									shorten
								/>
							</div>

							{#if $TransactionDetailsInterface.transaction.detailError || $TransactionDetailsInterface.transaction.lastError}
								<Note
									title={transactionNoteTitle}
									text={$TransactionDetailsInterface.transaction.lastError ? $TransactionDetailsInterface.transaction.lastError : $TransactionDetailsInterface.transaction.detailError}
									kind={transactionNoteType}
								/>
							{/if}

							<div>
								<Label text="Details" className="mb-0" />
								<table class="fs85 activity_details_tbl">
									{#if $TransactionDetailsInterface.transaction.description}
										<tr>
											<td class="text-muted">Description</td>
											<td>{$TransactionDetailsInterface.transaction.description}</td>
										</tr>
									{/if}
									<tr>
										<td class="text-muted">Transaction ID:</td>
										<td>
											{$TransactionDetailsInterface.transaction.id}
											<Clipboard clipboard={String($TransactionDetailsInterface.transaction.id)} />
										</td>
									</tr>
									<tr>
										<td class="text-muted">Txid</td>
										<td class="wb-all">
											{#if $TransactionDetailsInterface.transaction?.txID}
												{#if $TransactionDetailsInterface.transaction?.txBlockchainURL}
													<a href={$TransactionDetailsInterface.transaction?.txBlockchainURL} target="_blank">
														<Text truncate cutAt={30} clipboard={false} text={$TransactionDetailsInterface.transaction?.txID} />
													</a>
												{:else}
													<Text truncate cutAt={30} clipboard text={$TransactionDetailsInterface.transaction?.txID} />
												{/if}
											{:else}
												N/A
											{/if}
										</td>
									</tr>
									<tr>
										<td class="text-muted">Create Date:</td>
										<td>
											{FormatString.DateWithTime($TransactionDetailsInterface.transaction.createDate)}
										</td>
									</tr>
									<tr>
										<td class="text-muted">Transaction Date:</td>
										<td>
											{#if $TransactionDetailsInterface.transaction.confirmDate}
												{FormatString.DateWithTime($TransactionDetailsInterface.transaction.confirmDate)}
											{:else}
												--
											{/if}
										</td>
									</tr>
									<tr>
										<td class="text-muted">Transaction Speed:</td>
										<td>
											{eTransferSpeed[$TransactionDetailsInterface.transaction.transactionSpeed]}
										</td>
									</tr>
									{#if $TransactionDetailsInterface.transaction.timeToComplete !== 0}
										<tr>
											<td class="text-muted">{returnStatusType === 'pending' ? 'Estimate Completion' : 'Complete Time'}:</td>
											<td>
												{ticksToTime($TransactionDetailsInterface.transaction.timeToComplete)}
											</td>
										</tr>
									{/if}

									{#if $TransactionDetailsInterface.transaction.toAmount && $TransactionDetailsInterface.transaction.fromAmount}
										<tr>
											<td class="text-muted">From Amount:</td>
											<td>
												{#if $TransactionDetailsInterface.transaction.fromAmount === -100}
													DUST ({$TransactionDetailsInterface.transaction.fromCoinCode})
												{:else}
													{FormatString.Currency($TransactionDetailsInterface.transaction.fromAmount, { currency: $TransactionDetailsInterface.transaction.fromCoinCode, forceCrypto: true })}
												{/if}
											</td>
										</tr>
										<tr>
											<td class="text-muted">To Amount:</td>
											<td>
												{FormatString.Currency($TransactionDetailsInterface.transaction.toAmount, { currency: $TransactionDetailsInterface.transaction.toCoinCode, forceCrypto: true })}
											</td>
										</tr>
									{/if}
									<!-- {#if $TransactionDetailsInterface.transaction.estimateCoinAmount}
									<tr>
										<td class="text-muted">Estimated Receiving Amount:</td>
										<td>
											{$TransactionDetailsInterface.transaction.estimateCoinAmount}
										</td>
									</tr>
								{/if} -->
									<tr>
										<td class="text-muted">Network:</td>
										<td>
											{$TransactionDetailsInterface.transaction.network}
										</td>
									</tr>
									<tr>
										<td class="text-muted">Estimated Fee:</td>
										<td>
											{FormatString.Currency($TransactionDetailsInterface.transaction.estimateFee)}
										</td>
									</tr>
									{#if $TransactionDetailsInterface.transaction.cancelBy}
										<tr>
											<td class="text-muted">Cancelled By:</td>
											<td>
												{$TransactionDetailsInterface.transaction.cancelBy}
											</td>
										</tr>
									{/if}
									<tr>
										<td class="text-muted">Running Balance:</td>
										<td>
											{FormatString.Currency($TransactionDetailsInterface.transaction.runningBalance)}
										</td>
									</tr>
									<tr>
										<td class="text-muted">Destination:</td>
										<td>
											<Link text="Go To Blockchain" href={$TransactionDetailsInterface.transaction.destinationBlockchainURL} target="_blank" />
										</td>
									</tr>
									<tr>
										<td class="text-muted">Source:</td>
										<td>
											<Link text="Go To Blockchain" href={$TransactionDetailsInterface.transaction.sourceBlockchainURL} target="_blank" />
										</td>
									</tr>
								</table>
							</div>

							{#if $TransactionDetailsInterface.transaction?.approvals && $TransactionDetailsInterface.transaction.approvals.length}
								<div class="d-flex flex-column mb-2">
									<Label text="Transaction Approvals" className="mb-2" />
									<div class="d-flex flex-column gap-1">
										<table class="fs85 grid">
											<thead>
												<tr>
													<th class="text-muted">Approved By</th>
													<th class="text-muted">User ID</th>
													<th class="text-muted">Date</th>
												</tr>
											</thead>
											{#each $TransactionDetailsInterface.transaction.approvals as approval}
												<tr>
													<td>{approval.Value}</td>
													<td>{approval.ID}</td>
													<td>{FormatString.DateWithTime(approval.Value2)}</td>
												</tr>
											{/each}
										</table>
									</div>
								</div>
							{/if}

							{#if $TransactionDetailsInterface.transaction.externalPrivateInvoiceID}
								<div>
									<Label text={$TransactionDetailsInterface.transaction.externalPrivateInvoiceDetails ? 'Download Receipt' : 'Receipt'} className="mb-2" />
									<div class="d-flex flex-row gap-3">
										<Link
											text={$TransactionDetailsInterface.transaction.externalPrivateInvoiceDetails ? 'Simple Receipt' : 'Download Receipt'}
											icon="pdf"
											iconSize={14}
											onClick={async () => {
												processReceipt($TransactionDetailsInterface.transaction.externalPrivateInvoiceID, true);
											}}
										/>

										{#if $TransactionDetailsInterface.transaction.externalPrivateInvoiceDetails}
											<Link
												text="Detailed Receipt"
												icon="pdf"
												iconSize={14}
												onClick={async () => {
													processReceipt($TransactionDetailsInterface.transaction.externalPrivateInvoiceID, false);
												}}
											/>
										{/if}
									</div>
								</div>
							{/if}

							<div class="d-flex flex-column gap-1 ai-s">
								{#if $TransactionDetailsInterface.transaction.allowExpedite || $TransactionDetailsInterface.transaction.allowSlippage || (isColdTransaction && ($TransactionDetailsInterface.transaction.confirmStatus === eTransactionStatus.Pending || $TransactionDetailsInterface.transaction.confirmStatus === eTransactionStatus.AdminConfirmation))}
									<Label text="Transaction Actions" />
								{/if}

								<div class="d-flex flex-row gap-1 flex-wrap">
									{#if $TransactionDetailsInterface.transaction.allowExpedite}
										{#if !expedited}
											<Button
												icon="arrow-point-right"
												iconSize={11}
												text="Expedite Transaction"
												data-tip="Push this transaction through immediately (higher rates may apply)"
												kind="default"
												size="xs"
												className="btn-w1"
												onClick={expedite}
											/>
										{:else}
											<span class="t-6 fs90">Expedite triggered. Transaction will complete soon.</span>
										{/if}
									{/if}
									{#if $TransactionDetailsInterface.transaction.allowSlippage}
										<Button icon="percentage" text="Change Slippage" kind="default" size="xs" iconSize={11} className="btn-w1" onClick={() => _Transactions.initChangeSlippage()} />
									{/if}

									{#if isColdTransaction}
										{#if $TransactionDetailsInterface.transaction.confirmStatus === eTransactionStatus.Pending}
											<Button
												icon="close"
												text="Cancel Signature"
												kind="default"
												size="xs"
												iconSize={11}
												className="btn-w1"
												onClick={() => {
													cancelMPCSignature($TransactionDetailsInterface.transaction.id);
												}}
											/>
										{/if}
									{/if}
									{#if $TransactionDetailsInterface.transaction.confirmStatus === eTransactionStatus.AdminConfirmation && approvalsAvailableByTransactionID.includes($TransactionDetailsInterface.transaction.id)}
										<Button
											icon="check-black"
											text="Approve Transaction"
											kind="default"
											size="xs"
											iconSize={11}
											className="btn-w1"
											onClick={() => {
												handleApproval($TransactionDetailsInterface.transaction);
											}}
										/>
									{:else if $TransactionDetailsInterface.transaction.confirmStatus === eTransactionStatus.MPCSignature}
										<Button
											icon="key"
											text="Sign Transaction"
											kind="default"
											size="xs"
											iconSize={11}
											className="btn-w1"
											onClick={() => {
												handleApproval($TransactionDetailsInterface.transaction);
											}}
										/>
									{/if}
								</div>
								{#if isColdTransaction && $TransactionDetailsInterface.transaction.confirmStatus === eTransactionStatus.AdminConfirmation && approvalsAvailableByTransactionID.includes($TransactionDetailsInterface.transaction.id)}
									<span class="ns fs80 t-6 lh-sm mt-1 d-flex flex-row gap-2 justify-content-start justify-content-md-center align-items-center">
										<SvgIcon icon="key" size={$device.desktop ? 11 : 16} className="text-warning" />
										{#if $TransactionDetailsInterface.transaction.Account?._coldKeyAvailable}
											Your imported private key will be used to sign this transaction
										{:else}
											Private key will be required to sign this transaction
										{/if}
									</span>
								{/if}
							</div>
						</div>
					</div>
				{:else}
					<div class="d-flex flex-column gap-3 p-4 w100 text-center ai-c jc-c">
						<SvgIcon icon="app/cactus" size={60} />
						<span class="t-6">No transaction found</span>
					</div>
				{/if}
			{/key}
		{/if}
	</Modal>
{/if}

<!-- {#if detailedAccount}
	<AccountDetails bind:open={showAccountDetails} data={detailedAccount} />
{/if} -->

{#if $TransactionDetailsInterface.changeSlippage.open}
	<Modal
		bind:open={$TransactionDetailsInterface.changeSlippage.open}
		kind=""
		title="Change Slippage"
		widget
		width={450}
		actionText="Confirm"
		on:submit={() => _Transactions.changeSlippage()}
		on:close={() => handleGetTransactionDetailsRefresh($TransactionDetailsInterface.transaction.id, $TransactionDetailsInterface.transaction)}
	>
		<div class="d-flex flex-column">
			<span class="t-6 mb-2">Allowed Slippage</span>
			<Slider
				bind:minValue={$TransactionDetailsInterface.changeSlippage.newSlippage}
				min={0}
				max={10}
				inputMax={100}
				step={0.1}
				range={false}
				showInput
				shortCuts={[0.1, 0.5, 1, 3, 5]}
				inputSuffixSymbol="%"
				on:set={() => _Transactions.changeSlippageCalcEstimate($TransactionDetailsInterface)}
				on:slide={() => _Transactions.changeSlippageCalcEstimate($TransactionDetailsInterface)}
			/>

			<span class="t-6 mt-3 mb-1">Estimated Receiving Amount</span>
			<span class="fs120 t-6"
				>≈{FormatString.Currency($TransactionDetailsInterface.changeSlippage.newSlippageMinAmount, { currency: $TransactionDetailsInterface.transaction.toCoinCode, forceCrypto: true })}</span
			>
		</div>
	</Modal>
{/if}

<style>
	.activity_details_tbl tr td {
		margin-bottom: 8px;
	}
	.activity_details_tbl tr td:first-of-type {
		padding-right: 15px;
	}

	.grid th {
		background: var(--bg-white);
		padding: 3px 5px;
		border-bottom: 1px solid var(--border-color);
	}
	.grid tr td {
		background: var(--bg-whitesmoke);
		padding: 3px 5px;
	}
	/* .grid tr:nth-of-type(even) td {
		background: var(--table-zebra-even);
	} */
</style>
