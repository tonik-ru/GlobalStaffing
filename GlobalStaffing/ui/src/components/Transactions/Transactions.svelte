<script lang="ts">
	import { onMount } from 'svelte';
	import { Input, Button, Context, Table, ModalHandler } from '../../services/elements';
	import { Dates } from '../../services/utilities/Dates';
	import { FormatString } from '../../services/utilities/format';
	import { isProduction } from '../../services/utilities/general';
	import _ from '../../services/utilities/languages';
	import { accounts } from '../../services/utilities/stores';
	import { getAccounts } from '../Dashboard/services';
	import Dropdown from '../elements/Dropdown.svelte';
	import Progress from '../elements/Progress.svelte';
	import SvgIcon from '../elements/SvgIcon.svelte';
	import Tabs from '../elements/Tabs.svelte';
	import fullPageLoader from '../loaders/FullpageLoader';
	import { Transactions, TransactionsInterface } from './services';

	const core = new Transactions();

	onMount(async () => {
		if (!isProduction) {
			fullPageLoader();
			await getAccounts();
			await core.getUserProfiles();
			core.initData();
			fullPageLoader(false);
		}
	});

	const eTransactionType = {
		'0': 'Unknown',
		'1': 'Incoming',
		'2': 'ServiceFee',
		'3': 'ServiceTax',
		'4': 'ExchangeFee',
		'5': 'Vendor',
		'6': 'VendorAutoPay',
		'7': 'Reserved_NonTaxable',
		'8': 'Refund',
		'9': 'Transfer',
		'10': 'ServiceReplenish',
		'11': 'Consolidation',
		'12': 'ForwardIncoming',
	};

	const profileTypes = {
		'1': 'Wallet / Wallet',
		'2': 'Exchange / Wallet',
		'3': 'Exmo / Wallet',
		'4': 'Bitpay',
		'5': 'Wallet / Withdraw',
	};

	const eTransactionStatus = {
		AdminConfirmation: -1,
		Unknown: 0,
		Pending: 1,
		Complete: 2,
		Cancelled: 3,
		Processing: 4,
		ProcessingInt: 5,
		Step6: 6,
		Step7: 7,
		SentToDestination: 8,
		bbBurn: 9,
	};

	const transactionStatuses = {
		'-1': 'waiting admin confirmation',
		'0': 'unknown',
		'1': 'Pending',
		'2': 'Complete',
		'3': 'Cancelled',
		'4': 'Processing',
		'5': 'Processing Int',
		'6': 'Preparing Reserve',
		'7': 'Processing',
		'8': 'Almost Complete',
		'9': 'Cleanup',
	};

	const exchangeTaskState = {
		New: 0,
		NewV2: 1,
		NewDirect: 2,
		PreparingIntermediate: 5,
		PreparingDone: 7,
		ReadyForWalletTransfer: 10,
		PrepareReserve: 12,
		TransferingBB: 13,
		TransferingReserve: 14,
		BurnBB: 15,
		MoneySentFromWallet: 20,
		MoneySentFromWalletNetConfirmed: 25,
		MoneyArrivedToExchange: 30,
		ExchangeDone: 40,
		ReadyForWithdrawal: 45,
		WitdrawnFromExchange: 50,
		AwaitingConsolidation: 55,
		AwaitingMoneyAtBankWithdrawalExchange: 57,
		MoneyArrivedToBankWithdrawalExchange: 60,
		ExchangeDoneOnBankWithdrawalExchange: 65,
		WithdrawalToBankCreated: 70,
		Complete: 90,
		FinalSendingFromImmediate: 95,
		Cancelled: 100,
	};

	const publicTransactionTypeIDs = [5, 6, 7, 9];

	const getStatus = (transaction) => {
		let inputNeeded: boolean = false;
		let inputResetNeeded: boolean = false;
		let cancelAllowed: boolean = false;
		const state = transaction.exchangeState;
		const confirmStatus = transaction.confirmStatus;

		if (confirmStatus !== eTransactionStatus.Cancelled) {
			inputNeeded = transaction.profileType === 4 && transaction.exchangePauseReason !== 0 && transaction.withdrawInvoiceID === '';
			inputResetNeeded = transaction.profileType === 4 && transaction.exchangePauseReason !== 0 && transaction.withdrawInvoiceID !== '' && transaction.lastError !== '';
		}

		if (confirmStatus === eTransactionStatus.Complete || confirmStatus === eTransactionStatus.Cancelled) {
			cancelAllowed = false;
		} else {
			cancelAllowed = transaction.cancelBy === 0 && publicTransactionTypeIDs.includes(transaction.type) && transaction.reserveCount === 0;
		}

		if (new Date(transaction.createDate).getTime() > new Date().getTime() || confirmStatus === eTransactionStatus.AdminConfirmation) {
			inputNeeded = false;
		}

		let allowCancel = cancelAllowed && !inputNeeded && !inputResetNeeded;
		let finished = false;

		if (confirmStatus === eTransactionStatus.Complete || confirmStatus === eTransactionStatus.Cancelled) {
			finished = true;
			allowCancel = false;
		} else if (confirmStatus === eTransactionStatus.SentToDestination || confirmStatus === eTransactionStatus.bbBurn || confirmStatus === eTransactionStatus.Processing) {
			allowCancel = false;
		} else if ((confirmStatus === eTransactionStatus.Step6 || confirmStatus === eTransactionStatus.Step7) && transaction.toCoinCode.toUpperCase() !== 'USDC') {
			allowCancel = false;
		}

		const ret = {
			type: 0,
			allowCancel,
			finished,
			statusValue: '',
			value: 0,
			value2: '',
		};

		if (new Date(transaction.createDate).getTime() > new Date().getTime()) {
			ret.type = 1;
		} else if (
			(confirmStatus === eTransactionStatus.Processing ||
				confirmStatus === eTransactionStatus.ProcessingInt ||
				confirmStatus === eTransactionStatus.Step6 ||
				confirmStatus === eTransactionStatus.Step7 ||
				confirmStatus === eTransactionStatus.SentToDestination ||
				(confirmStatus === eTransactionStatus.Pending && transaction.exchangeState > 10)) &&
			transaction.exchangeState !== ''
		) {
			ret.type = 2;
			switch (state) {
				case exchangeTaskState.New:
				case exchangeTaskState.NewV2:
				case exchangeTaskState.NewDirect:
					ret.value = 5;
					ret.value2 = 'Transfer Started';
				case exchangeTaskState.PreparingIntermediate:
					ret.value = 10;
					ret.value2 = 'Preparing Wallet';
				case exchangeTaskState.PreparingDone:
					ret.value = 15;
					ret.value2 = 'Preparing Transfer';
				case exchangeTaskState.ReadyForWalletTransfer:
					ret.value = 20;
					ret.value2 = 'Transferring to Wallet';
				case exchangeTaskState.PrepareReserve:
					ret.value = 25;
					ret.value2 = 'Preparing Reserve';
				case exchangeTaskState.TransferingBB:
					ret.value = 26;
					ret.value2 = 'Internal Transfer';
				case exchangeTaskState.TransferingReserve:
					ret.value = 27;
					ret.value2 = 'Transferring Reserve';
				case exchangeTaskState.BurnBB:
					ret.value = 28;
					ret.value2 = 'Internal Ledger sync';
				case exchangeTaskState.MoneySentFromWallet:
					ret.value = 30;
					ret.value2 = 'Confirming Transfer';
				case exchangeTaskState.MoneySentFromWalletNetConfirmed:
					ret.value = 40;
					ret.value2 = 'Transferring to Exchange';
				case exchangeTaskState.MoneyArrivedToExchange:
					ret.value = 50;
					ret.value2 = 'Exchanging';
				case exchangeTaskState.ExchangeDone:
					ret.value = 60;
					ret.value2 = 'Withdrawing from Exchange';
				case exchangeTaskState.WitdrawnFromExchange:
				case exchangeTaskState.AwaitingConsolidation:
				case exchangeTaskState.AwaitingMoneyAtBankWithdrawalExchange:
					ret.value = 70;
					ret.value2 = 'Withdrawing from Exchange';
				case exchangeTaskState.MoneyArrivedToBankWithdrawalExchange:
					ret.value = 80;
					ret.value2 = 'Waiting to Withdraw to Bank';
				case exchangeTaskState.ExchangeDoneOnBankWithdrawalExchange:
				case exchangeTaskState.WithdrawalToBankCreated:
					ret.value = 90;
					ret.value2 = 'Withdrawing to Bank';
				case exchangeTaskState.Complete:
				case exchangeTaskState.FinalSendingFromImmediate:
					ret.value = 95;
					ret.value2 = 'Completing Transfer';
				case exchangeTaskState.Cancelled:
					ret.value = 0;
					ret.value2 = 'Cancelled';
				default:
					ret.value = 0;
					ret.value2 = 'unknown';
			}
		} else if (confirmStatus === eTransactionStatus.AdminConfirmation) {
			ret.type = 3;
		} else if (confirmStatus === eTransactionStatus.Pending && transaction.gasStatus !== eTransactionStatus.Complete) {
			ret.type = 4;
		} else if (confirmStatus === eTransactionStatus.Pending && transaction.feeStatus !== eTransactionStatus.Complete && transaction.feeStatus !== eTransactionStatus.Unknown) {
			ret.type = 5;
		} else {
			ret.type = 6;
			ret.statusValue = transactionStatuses[confirmStatus];
		}
		return ret;
	};
</script>

{#if !isProduction}
	<div class="w100">
		<div class="page_top_wTabs">
			<div class="container">
				<div class="content_title wMod">
					<div class="d-flex align-items-center">
						<h2>{_.GetLabel('Transactions')}</h2>
						<div class="ms-3">
							<Dropdown
								items={$accounts.filter((account) => account.type === 1 || account.type === 2)}
								itemsConstructor="text:name,value:address"
								bind:selectedValue={$TransactionsInterface.ui.walletAddress}
								on:select={() => core.switchAccount($TransactionsInterface.ui.walletAddress)} />
						</div>
					</div>
				</div>
				<div class="switch_tabs w100">
					{#if !$TransactionsInterface.data.hasAid}
						<Tabs
							sub
							full={false}
							tabs={[
								{ name: 'Debit', title: _.GetLabel('Credit/Debits'), icon: 'shield' },
								{ name: 'Schedule', title: _.GetLabel('Scheduled'), icon: 'payees' },
							]}
							bind:activeComponent={$TransactionsInterface.ui.activeComponent} />
					{:else}
						<Tabs sub tabs={[{ name: 'Transactions', title: 'Transactions', icon: 'shield' }]} bind:activeComponent={$TransactionsInterface.ui.activeComponent} />
					{/if}
				</div>
			</div>
		</div>
		<div class="container page_main clearfix">
			<div class="switch_tabs_component">
				<div class="switch_tabs_content">
					<div id="sw_schedule" class="switch_tab_box {$TransactionsInterface.ui.activeComponent === 'Schedule' ? 'active' : ''}">
						<div class="row tight scheduleBoxWrp">
							<div class="col col-sm-4">
								<div class="fg mb-3">
									<Input
										type="date"
										id="txtScheduleFromDate"
										size="lg"
										label={_.GetLabel('From')}
										autocomplete="off"
										placeholder={_.GetLabel('pFromDate')}
										bind:value={$TransactionsInterface.ui.txtScheduleFromDate}
										onInput={() => core.onDateChange(3)} />
								</div>
							</div>
							<div class="col col-sm-4">
								<div class="fg mb-3">
									<Input
										type="date"
										id="txtScheduleToDate"
										size="lg"
										label={_.GetLabel('To')}
										autocomplete="off"
										placeholder={_.GetLabel('pToDate')}
										bind:value={$TransactionsInterface.ui.txtScheduleToDate}
										onInput={() => core.onDateChange(4)} />
								</div>
							</div>
							<div class="col col-sm-4">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Recipient')}
										id="choScheduleProfile"
										itemsConstructor="text:name,value:id"
										items={[{ name: 'Any', id: '' }, ...$TransactionsInterface.data.profiles]}
										bind:selectedValue={$TransactionsInterface.ui.choScheduleProfile} />
								</div>
							</div>
						</div>
						<Button text={_.GetLabel('Search')} kind="primary" size="lg" className="btn-w2 btn-glow trans_acBtn mw100" onClick={() => core.search(1)} />
						<div id="divResultScheduled" class="trans_results">
							<div class="trans_resultsHead">
								<div class="trans_resLine left">
									<span>
										<span class="muted">{_.GetLabel('Transactions')}</span>
										<span class="trans_res_value">{$TransactionsInterface.data.scheduled.totalTransactions}</span>
									</span>
								</div>
								<div class="trans_resLine left">
									<span>
										<span class="muted">{_.GetLabel('Total')}</span>
										<span class="trans_res_value">{FormatString.Currency($TransactionsInterface.data.scheduled.totalMoney)}</span>
									</span>
								</div>
								<div class="trans_resLine right">
									<Button text={_.GetLabel('Download')} size="lg" kind="default" onClick={() => core.download(1)} />
								</div>
							</div>
							<Table tiny mobileColumnsIndex="0,1,2,3">
								<thead>
									<tr>
										<th>{_.GetLabel('Receipient')}</th>
										<th>{_.GetLabel('Type')}</th>
										<th>{_.GetLabel('Next Payment')}</th>
										<th>{_.GetLabel('Amount')}</th>
										<th>{_.GetLabel('Coin')}</th>
										<th>{_.GetLabel('Last Payment')}</th>
										<th class="action" />
									</tr>
								</thead>
								<tbody>
									{#if $TransactionsInterface.data.scheduled.transactions.length === 0}
										<tr class="tbl_row_no_records"><td colspan="12">{_.GetLabel('No records were found')}</td></tr>
									{:else}
										{#each $TransactionsInterface.data.scheduled.transactions as item}
											<tr class="gridRow">
												<td>
													{#if item.profile.description !== ''}
														{@html `${item.profile.name}<br/><span class='muted smaller'>${item.profile.description.substring(0, 20)}</span>`}
													{:else}
														{item.profile.name}
													{/if}
												</td>
												<td>{profileTypes[item.Type] || item.Type}</td>
												<td>{item.nextTransaction}</td>
												<td>{item.amount}</td>
												<td>{item.coinCode}</td>
												<td>{item.lastTransaction}</td>
												<td class="action">
													<Context items={[{ text: _.GetLabel('Remove'), onClick: () => {} }]} />
												</td>
											</tr>
										{/each}
									{/if}
								</tbody>
							</Table>
						</div>
					</div>
					<div id="sw_debit" class="switch_tab_box {$TransactionsInterface.ui.activeComponent === 'Debit' ? 'active' : ''}">
						<div class="row tight scheduleBoxWrp">
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Type')}
										search
										items={[
											{ text: 'Any', value: '' },
											{ text: 'Incoming', value: '1' },
											{ text: 'Non Taxable', value: '7' },
											{ text: 'Refund', value: '8' },
											{ text: 'Service Fee', value: '2' },
											{ text: 'Service Tax', value: '3' },
											{ text: 'System Fee', value: '4' },
											{ text: 'Taxable', value: '6' },
											{ text: 'Transfer', value: '9' },
											{ text: 'Unknown', value: '0' },
											{ text: 'Vendor', value: '5' },
										]}
										bind:selectedValue={$TransactionsInterface.ui.cboType} />
								</div>
							</div>
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Input
										type="date"
										size="lg"
										label={_.GetLabel('From')}
										autocomplete="off"
										placeholder={_.GetLabel('pFromDate')}
										bind:value={$TransactionsInterface.ui.txtFromDate}
										onInput={() => core.onDateChange(1)} />
								</div>
							</div>
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Input
										type="date"
										size="lg"
										label={_.GetLabel('To')}
										autocomplete="off"
										placeholder={_.GetLabel('pToDate')}
										bind:value={$TransactionsInterface.ui.txtToDate}
										onInput={() => core.onDateChange(2)} />
								</div>
							</div>
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Input
										type="text"
										id="txtID"
										size="lg"
										label={_.GetLabel('ID')}
										autocomplete="off"
										placeholder={_.GetLabel('pTranID')}
										bind:value={$TransactionsInterface.ui.txtID} />
								</div>
							</div>
						</div>
						<div class="row tight scheduleBoxWrp" id="trans_advtfilters1">
							<div class="col col-sm-4">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Vendor')}
										id="cboProfile"
										search
										itemsConstructor="text:name,value:id"
										items={[{ name: 'Any', id: '' }, ...$TransactionsInterface.data.profiles]}
										bind:selectedValue={$TransactionsInterface.ui.cboProfile} />
								</div>
							</div>
							<div class="col col-sm-4">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Status')}
										id="cboStatus"
										items={[
											{ text: 'Any', value: '' },
											{ text: 'Almost Complete', value: '8' },
											{ text: 'Cancelled', value: '3' },
											{ text: 'Cleanup', value: '9' },
											{ text: 'Complete', value: '2' },
											{ text: 'Pending', value: '1' },
											{ text: 'Preparing Reserve', value: '6' },
											{ text: 'Processing', value: '4' },
											{ text: 'Processing', value: '7' },
											{ text: 'Processing Int', value: '5' },
											{ text: 'unknown', value: '0' },
											{ text: 'waiting admin confirmation', value: '-1' },
										]}
										bind:selectedValue={$TransactionsInterface.ui.cboStatus} />
								</div>
							</div>
							<div class="col col-sm-4">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Invoice')}
										id="cboInvoice"
										search
										items={[
											{ text: 'Any', value: '' },
											{ text: 'Attached All', value: '1' },
											{ text: 'Attached Internal', value: '2' },
											{ text: 'Attached Public', value: '3' },
											{ text: 'Attached Private', value: '4' },
											{ text: 'Pending Internal', value: '5' },
											{ text: 'Pending Public', value: '6' },
											{ text: 'Pending Private', value: '7' },
										]}
										bind:selectedValue={$TransactionsInterface.ui.cboInvoice} />
								</div>
							</div>
						</div>
						<Button text={_.GetLabel('Search')} kind="primary" size="lg" className="btn-w2 btn-glow trans_acBtn mw100" onClick={() => core.search(2)} />
						<div id="divResultDebit" class="trans_results">
							<div class="trans_resultsHead">
								<div class="trans_resLine left">
									<span>
										<span class="muted">{_.GetLabel('Transactions')}</span>
										<span class="trans_res_value">{$TransactionsInterface.data.debit.totalTransactions}</span>
									</span>
								</div>
								<div class="trans_resLine left">
									<span>
										<span class="muted">{_.GetLabel('Credits')}</span>
										<span class="trans_res_value">{FormatString.Currency($TransactionsInterface.data.debit.totalCredits)}</span>
									</span>
								</div>
								<div class="trans_resLine left">
									<span>
										<span class="muted">{_.GetLabel('Debits')}</span>
										<span class="trans_res_value">{FormatString.Currency($TransactionsInterface.data.debit.totalDebits)}</span>
									</span>
								</div>
								<div class="trans_resLine left">
									<span>
										<span class="muted">{_.GetLabel('Pending Refund')}</span>
										<span class="trans_res_value">{FormatString.Currency($TransactionsInterface.data.debit.pendingRefund)}</span>
									</span>
								</div>
								<div class="trans_resLine right">
									<Button text={_.GetLabel('Download')} size="lg" kind="default" onClick={() => core.download(2)} />
								</div>
							</div>
							<Table tiny mobileColumnsIndex="0,1,2,3">
								<thead>
									<tr>
										<th>{_.GetLabel('Date')}</th>
										<th>{_.GetLabel('Type')}</th>
										<th>{_.GetLabel('Invoice')}</th>
										<th>{_.GetLabel('PO')}</th>
										<th>{_.GetLabel('Recipient')}</th>
										<th>{_.GetLabel('Status')}</th>
										<th>{_.GetLabel('Sent')}</th>
										<th>{_.GetLabel('Received')}</th>
										<th>{_.GetLabel('Coin')}</th>
										<th>{_.GetLabel('Balance')}</th>
										<th>{_.GetLabel('Note')}</th>
										<th class="action" />
									</tr>
								</thead>
								<tbody>
									{#if $TransactionsInterface.data.debit.transactions.length === 0}
										<tr class="tbl_row_no_records"><td colspan="12">{_.GetLabel('No records were found')}</td></tr>
									{:else}
										{#each $TransactionsInterface.data.debit.transactions as item}
											<tr class="gridRow">
												<td>{FormatString.Date(item.createDate)}</td>
												<td>
													{#if item.type !== 9 && item.toWalletBB !== '' && !item.toWalletBB.startsWith('card:') && !item.toWalletBB.startsWith('DebitCard:')}
														{@html `${eTransactionType[item.type]}<br/>( ${item.toWalletBB.slice(-4)} )`}
													{:else}
														{@html eTransactionType[item.type]}
													{/if}
												</td>
												<td>{item.invoice}</td>
												<td>{item.po}</td>
												<td>
													{#if item.description !== ''}
														{#if item.agreement !== ''}
															{@html `${item.name}<br/><span class='muted smaller'>${item.description}</span><br/><span class='muted smaller'>${item.agreement}</span>`}
														{:else}
															{@html `${item.name}<br/><span class='muted smaller'>${item.description}</span>`}
														{/if}
													{:else if item.agreement !== ''}
														{@html `${item.name}<br/><span class='muted smaller'>${item.agreement}</span>`}
													{:else}
														{item.name}
													{/if}
												</td>
												<td>
													<div class="tStatus">
														<span class="mt-1 mb-1 dib t_status_label">
															{#if getStatus(item).type === 1}
																{_.GetLabel('Scheduled')}-${Dates.DateText(item.createDate, 2)}
															{:else if getStatus(item).type === 2}
																{_.GetLabel(getStatus(item).value2)}
															{:else if getStatus(item).type === 3}
																{_.GetLabel('Waiting Admin Confirmation')}
															{:else if getStatus(item).type === 4}
																{_.GetLabel('refillingGas')}
															{:else if getStatus(item).type === 5}
																{_.GetLabel('refillingEscrow')}
															{:else if getStatus(item).type === 6}
																{_.GetLabel(getStatus(item).statusValue)}
															{/if}
														</span>
														{#if getStatus(item).type === 2}
															<Progress className="trans_p_prog" progress={getStatus(item).value} />
														{/if}
														{#if getStatus(item).allowCancel}
															<Button
																text={_.GetLabel('Cancel Payment')}
																kind="default"
																size="xxxs"
																className="trans_statusLnk mb-1 round"
																icon="close"
																iconSize="xxxxxs"
																onClick={() => core.cancelPayment(item.ID)} />
														{/if}
													</div>
												</td>
												<td>{FormatString.Currency(item.fromAmountFiat)}</td>
												<td>{FormatString.Currency(item.subTotal)}</td>
												<td>{`${item.toAmount} ${item.toCoinCode}`}</td>
												<td>{FormatString.Currency(item.runningBalance)}</td>
												<td>{item.notes}</td>
												<td class="action">
													<Context
														items={[
															{ text: _.GetLabel('Edit Note'), onClick: () => core.editNote(item.ID, item.notes) },
															{ text: _.GetLabel('Transaction Details'), onClick: () => core.transactionDetails(item.txID, item.toCoinCode) },
															{ text: _.GetLabel('Source Wallet'), onClick: () => core.sourceWallet(item.fromAddress, item.fromCoinCode) },
														]} />
												</td>
											</tr>
										{/each}
									{/if}
								</tbody>
							</Table>
						</div>
					</div>
				</div>
			</div>
		</div>
	</div>
	<ModalHandler title="Edit Note" type="Modal" on:submit={() => core.saveTransaction()} on:close={() => core.closeModal()} bind:open={$TransactionsInterface.modal.open} actionText="Confirm">
		<div class="px-4">
			<Input type="text" label="Note" bind:value={$TransactionsInterface.modal.notes} />
		</div>
	</ModalHandler>
{/if}

<style>
	.tbl_row_no_records > td {
		padding: 20px;
		font-size: 20px;
		font-weight: bold;
		text-align: center;
	}
</style>
