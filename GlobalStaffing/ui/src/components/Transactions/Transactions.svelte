<script lang="ts">
	import { onMount } from 'svelte';
	import { Input, Button, Context, Table, ModalHandler, DataGrid } from '../../services/elements';
	import { Dates } from '../../services/utilities/Dates';
	import { FormatString } from '../../services/utilities/format';
	import { isProduction } from '../../services/utilities/general';
	import _ from '../../services/utilities/languages';
	import { accounts, accountsIncludingSub, accountInformation } from '../../services/utilities/stores';
	import { getAccounts } from '../Dashboard/services';
	import Dropdown from '../elements/Dropdown.svelte';
	import Progress from '../elements/Progress.svelte';
	import SvgIcon from '../elements/SvgIcon.svelte';
	import Tabs from '../elements/Tabs.svelte';
	import { itemsTotal } from '../Invoices/services';
	import fullPageLoader from '../loaders/FullpageLoader';
	import UiTester from '../UITester.svelte';
	import { Transactions, TransactionsInterface } from './services';

	const core = new Transactions();

	let isMounted = false;
	onMount(async () => {
		await getAccounts();
		await core.getProfiles();
		await core.initData();
		isMounted = true;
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

	const publicTransactionTypeIDs = [5, 6, 7, 9];
</script>

{#if isMounted}
	<div class="w100">
		<div class="page_top_wTabs">
			<div class="container">
				<div class="content_title wMod">
					<div class="d-flex align-items-center">
						<h2>{_.GetLabel('Transactions')}</h2>
						<div class="ms-3">
							<!-- for multicoin accounts take the parent name and pass first subaccount's wallet address as value, server will merge transactions for a whole multicoin account and show all transactions for all the coins -->
							<Dropdown
								search
								forceDefault={[{ displayNameShort: 'All Wallets', id: 'all' }]}
								items={$accountsIncludingSub.filter((a) => ((a.isTransferAllowed || a.isPaymentAllowed || a.type == 6 || a.type == 4) && !a.isCreditAccount) || a.subAccount)}
								itemsConstructor="text:displayNameShort,value:id,value2:address,value3:type,value4:GroupID"
								bind:selectedValue={$TransactionsInterface.ui.accountID}
								bind:selectedValue2={$TransactionsInterface.ui.walletAddress}
								bind:selectedValue3={$TransactionsInterface.ui.accountType}
								bind:selectedValue4={$TransactionsInterface.ui.accountGroupID} />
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
														{item.profile.name}<br />
														<span class="muted smaller">{item.profile.description.substring(0, 20)}</span>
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

						{#if $TransactionsInterface.data.debit.transactions.length === 0}
							{#if $TransactionsInterface.ui.searched}
								<h6 class="w100 db text-center mt-3">{_.GetLabel('No records were found')}</h6>
							{/if}
						{:else}
							<div id="divResultDebit" class="trans_results mb-5">
								<div class="trans_resultsHead">
									<div class="trans_resLine left">
										<span>
											<span class="muted">{_.GetLabel('Transactions')}</span>
											<span class="trans_res_value">{$TransactionsInterface.data.debit.totalTransactions}</span>
										</span>
									</div>

									{#if $TransactionsInterface.ui.searchSource != 'all'}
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
										{#if $TransactionsInterface.data.debit.pendingRefund}
											<div class="trans_resLine left">
												<span>
													<span class="muted">{_.GetLabel('Pending Refund')}</span>
													<span class="trans_res_value">{FormatString.Currency($TransactionsInterface.data.debit.pendingRefund)}</span>
												</span>
											</div>
										{/if}

										<div class="trans_resLine right">
											<Button text={_.GetLabel('Download')} size="lg" kind="default" onClick={() => core.download(2)} />
										</div>
									{/if}
								</div>

								<DataGrid search dynamicHeaders={$TransactionsInterface.ui.gridHeaders}>
									{#each $TransactionsInterface.data.debit.transactions as item}
										<div class="g-r">
											{#if !$TransactionsInterface.ui.gridByAccountType || $TransactionsInterface.ui.gridByAccountType == 1 || $TransactionsInterface.ui.gridByAccountType == 2 || $TransactionsInterface.ui.gridByAccountType == 3}
												<div class="g-c">
													{FormatString.Date(item.createDate)}
												</div>

												<div class="g-c">
													{#if item.type !== 9 && item.toWalletBB !== '' && !item.toWalletBB.startsWith('card:') && !item.toWalletBB.startsWith('DebitCard:')}
														{eTransactionType[item.type]}<br />
														( {item.toWalletBB.slice(-4)} )
													{:else}
														{eTransactionType[item.type]}
													{/if}
												</div>
												<div class="g-c">{item.invoice}</div>
												<div class="g-c">{item.po}</div>
												<div class="g-c">
													{#if item.description !== ''}
														{#if item.agreement !== ''}
															{item.name}<br />
															<span class="muted smaller">{item.description}</span><br />
															<span class="muted smaller">{item.agreement}</span>
														{:else}
															{item.name}<br />
															<span class="muted smaller">{item.description}</span>
														{/if}
													{:else if item.agreement !== ''}
														{item.name}<br />
														<span class="muted smaller">{item.agreement}</span>
													{:else}
														{item.name}
													{/if}
												</div>
												<div class="g-c">
													<div class="tStatus">
														<span class="mt-1 mb-1 dib t_status_label">
															{_.GetLabel(item.processStateText)}
														</span>
														{#if item.processState != 2 && item.processState != 3}
															<Progress className="trans_p_prog" progress={item.processState} />
														{/if}
														{#if item.allowCancel}
															<Button
																text={_.GetLabel('Cancel Payment')}
																kind="default"
																size="xxxs"
																className="trans_statusLnk mb-1 round"
																icon="close"
																iconSize="xxxxxs"
																onClick={() => core.cancelTransaction(item.ID)} />
														{/if}
													</div>
												</div>
												<div class="g-c">{FormatString.Currency(item.fromAmountFiat)}</div>
												<div class="g-c">{FormatString.Currency(item.subTotal)}</div>
												<div class="g-c">{`${item.toAmount} ${item.toCoinCode}`}</div>
												<div class="g-c">{FormatString.Currency(item.runningBalance)}</div>
												<div class="g-c">{item.notes}</div>
												<div class="g-c action">
													<Context
														className="hasTitle"
														items={[
															{ text: _.GetLabel('Edit Note'), onClick: () => core.editNote(item.ID, item.notes) },
															{ text: _.GetLabel('Transaction Details'), onClick: () => core.transactionDetails(item.txID, item.network) },
															{ text: _.GetLabel('Source Wallet'), onClick: () => core.sourceWallet(item.fromAddress, item.network) },
															item.externalPrivateInvoiceID ? { text: _.GetLabel('Receipt'), onClick: () => core.sourceWallet(item.fromAddress, item.network) } : null,
															item.externalPrivateInvoiceDetails ? { text: 'Details', onClick: () => core.sourceWallet(item.fromAddress, item.network) } : null,
														]}>
														<span class="gs_cm_title d-flex align-items-center w100">ID: {item.ID}</span>
													</Context>
												</div>
											{:else if $TransactionsInterface.ui.gridByAccountType == 6}
												<div class="g-c">{FormatString.Date(item.dt)}</div>
												<div class="g-c">{item.type}</div>
												<div class="g-c">{item.merchantName}</div>
												<div class="g-c">{item.desciption}</div>
												<div class="g-c">{FormatString.Currency(item.amount)}</div>
											{/if}
										</div>
									{/each}
								</DataGrid>

								<!-- <Table tiny mobileColumnsIndex="0,1,2,3" search>
								
								<tbody>
									{#if $TransactionsInterface.data.debit.transactions.length === 0}
										<tr class="tbl_row_no_records"><td colspan="12">{_.GetLabel('No records were found')}</td></tr>
									{:else}
										
									{/if}
								</tbody>
							</Table> -->
							</div>
						{/if}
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
