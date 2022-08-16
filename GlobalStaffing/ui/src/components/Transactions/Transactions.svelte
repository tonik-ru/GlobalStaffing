<script lang="ts">
	import { onMount } from 'svelte';
	import { Input, Button, Context, Table, ModalHandler, DataGrid, Daterange, Boundary } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import { device } from '../../services/utilities/general';
	import _ from '../../services/utilities/languages';
	import { accountInformation, accountsIncludingSub } from '../../services/utilities/stores';
	import { getAccounts } from '../Dashboard/services';
	import { Transactions, TransactionsInterface, eApproveStatus } from './services';
	import CheckboxBasic from '../elements/CheckboxBasic.svelte';
	import Dropdown from '../elements/Dropdown.svelte';
	import Progress from '../elements/Progress.svelte';
	import Tabs from '../elements/Tabs.svelte';
	import VirtualList from '../elements/VirtualList.svelte';
	import Device from '../helpers/Device.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';

	const core = new Transactions();

	let isMounted = false;
	onMount(async () => {
		await getAccounts();
		await core.getProfiles();
		await core.initData();
		isMounted = true;

		setTimeout(async () => {
			if (location.search) {
				await core.search(2);
			}
		}, 300);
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
	let isShown = false;

	function toggleShow() {
		isShown = !isShown;
	}
</script>

<Boundary onError={console.error}>
	<div class="w100">
		<div class="container">
			<div class="d-flex align-items-center my-3">
				<Device type="desktop">
					<h2>{_.GetLabel('Transactions')}</h2>
				</Device>
				<div class={$device.desktop ? 'ms-3' : 'w100'}>
					<!-- for multicoin accounts take the parent name and pass first subaccount's wallet address as value, server will merge transactions for a whole multicoin account and show all transactions for all the coins -->
					<Dropdown
						search
						forceDefault={[{ displayNameShort: 'All Wallets', id: 'all' }]}
						items={$accountsIncludingSub.filter((a) => ((a.isTransferAllowed || a.isPaymentAllowed || a.type == 6 || a.type == 4) && !a.isCreditAccount && !a.multiCoin) || a.subAccount)}
						itemsConstructor="text:displayNameShort,value:id,value2:address,value3:type"
						bind:selectedValue={$TransactionsInterface.ui.accountID}
						bind:selectedValue2={$TransactionsInterface.ui.walletAddress}
						bind:selectedValue3={$TransactionsInterface.ui.accountType} />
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
							{ name: 'Quickbooks', title: _.GetLabel('Quickbooks'), icon: 'payees', visibility: $accountInformation.accountingToken },
						]}
						bind:activeComponent={$TransactionsInterface.ui.activeComponent} />
				{:else}
					<Tabs sub tabs={[{ name: 'Transactions', title: 'Transactions', icon: 'shield' }]} bind:activeComponent={$TransactionsInterface.ui.activeComponent} />
				{/if}
			</div>
		</div>
		<div class="container page_main clearfix">
			{#if isMounted}
				<div class="switch_tabs_component">
					<div class="switch_tabs_content">
						<div id="sw_schedule" class="switch_tab_box {$TransactionsInterface.ui.activeComponent === 'Schedule' ? 'active' : ''}">
							<div class="row tight scheduleBoxWrp">
								<div class="col col-sm-6">
									<div class="fg mb-3">
										<Daterange
											label="Date Range"
											bind:startDate={$TransactionsInterface.ui.minTxtScheduleDate}
											bind:endDate={$TransactionsInterface.ui.maxTxtScheduleDate}
											maxDate={new Date()}
											preset="last 30 days" />
									</div>
								</div>
								<div class="col col-sm-6">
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
								{#if $TransactionsInterface.ui.resultsLoading}
									<ActivityLoader />
								{:else if $TransactionsInterface.data.scheduled.transactions.length === 0}
									{#if $TransactionsInterface.data.scheduled.searched}
										<h6 class="w100 db text-center mt-3">{_.GetLabel('No records were found')}</h6>
									{/if}
								{:else}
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
									<DataGrid
										search
										dynamicHeaders={[
											{ text: _.GetLabel('Receipient') },
											{ text: _.GetLabel('Type') },
											{ text: _.GetLabel('Next Payment') },
											{ text: _.GetLabel('Amount') },
											{ text: _.GetLabel('Coin') },
											{ text: _.GetLabel('Last Payment') },
											{ text: '', class: 'action' },
										]}>
										{#each $TransactionsInterface.data.scheduled.transactions as item}
											<div class="g-r">
												<div class="g-c">
													{#if item.profile.description !== ''}
														{item.profile.name}<br />
														<span class="muted smaller">{item.profile.description.substring(0, 20)}</span>
													{:else}
														{item.profile.name}
													{/if}
												</div>
												<div class="g-c">{profileTypes[item.Type] || item.Type}</div>
												<div class="g-c">{item.nextTransaction}</div>
												<div class="g-c">{item.amount}</div>
												<div class="g-c">{item.coinCode}</div>
												<div class="g-c">{item.lastTransaction}</div>
												<div class="g-c action">
													<Context className="hasTitle" items={[{ text: _.GetLabel('Remove'), onClick: () => {} }]}>
														<span class="gs_cm_title d-flex align-items-center w100">ID: {item.ID}</span>
													</Context>
												</div>
											</div>
										{/each}
									</DataGrid>
								{/if}
							</div>
						</div>
						<div id="sw_debit" class="switch_tab_box {$TransactionsInterface.ui.activeComponent === 'Debit' ? 'active' : ''}">
							<div class="row tight scheduleBoxWrp">
								<div class="col col-sm-4">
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
								<div class="col col-sm-4">
									<div class="fg mb-3">
										<Daterange
											label="Date Range"
											bind:startDate={$TransactionsInterface.ui.minTxtDebitDate}
											bind:endDate={$TransactionsInterface.ui.maxTxtDebitDate}
											maxDate={new Date()}
											preset="last 30 days" />
									</div>
								</div>

								<div class="col col-sm-4">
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
							{#if !$device.mobile || ($device.mobile && isShown)}
								<div class="row tight scheduleBoxWrp">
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
												search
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
													{ text: 'Unknown', value: '0' },
													{ text: 'Waiting admin confirmation', value: '-1' },
												]}
												bind:selectedValue={$TransactionsInterface.ui.cboStatus} />
										</div>
									</div>
									<div class="col col-sm-4">
										<div class="fg mb-3">
											<Dropdown
												label={_.GetLabel('Invoice')}
												id="cboInvoice"
												items={[
													{ text: 'Any', value: '' },
													{ text: 'Attached All', value: '1' },
													{ text: 'Attached Internal', value: '2' },
													{ text: 'Attached Private', value: '4' },
													{ text: 'Attached Public', value: '3' },
													{ text: 'Pending Internal', value: '5' },
													{ text: 'Pending Private', value: '7' },
													{ text: 'Pending Public', value: '6' },
												]}
												bind:selectedValue={$TransactionsInterface.ui.cboInvoice} />
										</div>
									</div>
								</div>
							{/if}
							{#if $device.mobile}
								<Button text={'Advanced Filters'} kind="default" icon={isShown ? 'close' : 'add-plus'} size="sm" className="mb-3 mt-1 mw100" onClick={() => toggleShow()} />
							{/if}
							<Button text={_.GetLabel('Search')} kind="primary" size="lg" className="btn-w2 btn-glow trans_acBtn mw100" onClick={() => core.search(2)} />

							<div id="divResultDebit" class="trans_results mb-5">
								{#if $TransactionsInterface.ui.resultsLoading}
									<ActivityLoader />
								{:else if $TransactionsInterface.data.debit.transactions.length === 0}
									{#if $TransactionsInterface.data.debit.searched}
										<h6 class="w100 db text-center mt-3">{_.GetLabel('No records were found')}</h6>
									{/if}
								{:else}
									<div class="trans_resultsHead">
										<div class="trans_resLine left">
											<span>
												<span class="muted">{_.GetLabel('Transactions')}</span>
												<span class="trans_res_value">{$TransactionsInterface.data.debit.totalTransactions}</span>
											</span>
										</div>

										{#if $TransactionsInterface.data.debit.searchSource != 'all'}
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
												<!-- <Button text={_.GetLabel('Download')} size="lg" kind="default" onClick={() => core.download(2)} /> -->
												<Button text={_.GetLabel('Download')} size="lg" kind="default" onClick={() => window.open('/reports')} />
											</div>
										{/if}
									</div>

									<DataGrid
										search
										dynamicHeaders={$TransactionsInterface.data.debit.gridHeaders}
										mobileFlex={false}
										tabletColumnsIndex="0,1,2,3,4,5,11"
										mobileColumnsIndex="0,1,2,11">
										{#each $TransactionsInterface.data.debit.transactions as item}
											<div class="g-r">
												{#if !$TransactionsInterface.data.debit.gridByAccountType || $TransactionsInterface.data.debit.gridByAccountType == 1 || $TransactionsInterface.data.debit.gridByAccountType == 2 || $TransactionsInterface.data.debit.gridByAccountType == 3}
													<div class="g-c">
														{FormatString.Date(item.createDate)}
													</div>

													<div class="g-c">
														{#if item.type !== 9 && item.toWalletBB && !item.toWalletBB.startsWith('card:') && !item.toWalletBB.startsWith('DebitCard:')}
															{eTransactionType[item.type]}<br />
															( {item.toWalletBB.slice(-4)} )
														{:else}
															{eTransactionType[item.type]}
														{/if}
													</div>
													{#if $TransactionsInterface.data.debit.headerRules.showInvoice}
														<div class="g-c">{item.invoice}</div>
													{/if}
													{#if $TransactionsInterface.data.debit.headerRules.showPO}
														<div class="g-c">{item.po}</div>
													{/if}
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
														<div class="d-flex flex-column">
															<span class="db lh-1 fs85 text-muted nowrap">
																{item.processStateText}
															</span>
															{#if item.processState != 2 && item.processState != 3}
																<Progress className="trans_p_prog mb-1" progress={item.processState} />
															{/if}
															{#if item.allowCancel}
																<Button
																	text={_.GetLabel('Cancel Payment')}
																	kind="default"
																	size="xxs"
																	className="round p-1"
																	icon="close"
																	iconSize={8}
																	onClick={() => core.cancelTransaction(item.ID)} />
															{/if}
														</div>
													</div>
													<div class="g-c">{FormatString.Currency(item.fromAmountFiat)}</div>
													<div class="g-c">{FormatString.Currency(item.toAmountFiat)}</div>
													<div class="g-c">{`${item.toAmount} ${item.toCoinCode}`}</div>
													<div class="g-c">{FormatString.Currency(item.runningBalance)}</div>
													{#if $TransactionsInterface.data.debit.headerRules.showNote}
														<div class="g-c text-break">{item.notes}</div>
													{/if}
													<div class="g-c action">
														<Context
															className="hasTitle"
															items={[
																{ text: _.GetLabel('Edit Note'), onClick: () => core.editNote(item.ID, item.notes) },
																item.blockchainURL ? { text: _.GetLabel('Transaction Details'), onClick: () => window.open(item.blockchainURL, '_blank') } : null,
																item.externalPrivateInvoiceID ? { text: _.GetLabel('Receipt'), onClick: () => core.getReceipt(item.externalPrivateInvoiceID) } : null,
																item.externalPrivateInvoiceDetails ? { text: 'Details', onClick: () => core.getReceipt(item.externalPrivateInvoiceID, false) } : null,
																item.sourceBlockchainURL ? { text: _.GetLabel('Source Wallet'), onClick: () => window.open(item.sourceBlockchainURL, '_blank') } : null,
																item.destinationBlockchainURL
																	? { text: 'Destination Wallet', onClick: () => window.open(item.destinationBlockchainURL, '_blank') }
																	: null,
															]}>
															<span class="gs_cm_title d-flex align-items-center w100">ID: {item.ID}</span>
														</Context>
													</div>
												{:else if $TransactionsInterface.data.debit.gridByAccountType == 6}
													<div class="g-c">{FormatString.Date(item.dt)}</div>
													<div class="g-c">{item.type}</div>
													<div class="g-c">{item.merchantName}</div>
													<div class="g-c">{item.desciption}</div>
													<div class="g-c">{FormatString.Currency(item.amount)}</div>
												{/if}
											</div>
										{/each}
									</DataGrid>
								{/if}
							</div>
						</div>
						<div id="sw_quickbooks" class="switch_tab_box {$TransactionsInterface.ui.activeComponent === 'Quickbooks' ? 'active' : ''}">
							<div class="row tight scheduleBoxWrp">
								<div class="col col-sm-4">
									<div class="fg mb-3">
										<Dropdown
											label={_.GetLabel('Status')}
											id="cboQBStatus"
											items={[
												{ text: 'Pending', value: '0' },
												{ text: 'Approved', value: '1' },
												{ text: 'Synced', value: '2' },
											]}
											bind:selectedValue={$TransactionsInterface.ui.cboQBStatus} />
									</div>
								</div>
							</div>
							<Button text={_.GetLabel('Search')} kind="primary" size="lg" className="btn-w2 btn-glow trans_acBtn mw100" onClick={() => core.search(3)} />

							<div id="divResultQuickBooks" class="trans_results">
								{#if $TransactionsInterface.ui.resultsLoading}
									<ActivityLoader />
								{:else if $TransactionsInterface.data.quickBooks.transactions.length === 0}
									{#if $TransactionsInterface.data.quickBooks.searched}
										<h6 class="w100 db text-center mt-3">{_.GetLabel('No records were found')}</h6>
									{/if}
								{:else}
									<div id="divResultDebit" class="trans_results mb-5">
										{#if $TransactionsInterface.data.quickBooks.checkedRows.filter((item) => item.checked == true).length > 0}
											<div class="trans_db_floatHdr d-flex justify-content-between borderRadius">
												<div class="fs120 mt-2 ">
													{$TransactionsInterface.data.quickBooks.checkedRows.filter((item) => item.checked == true).length} items selected
												</div>
												<div>
													<Button
														text={_.GetLabel('Approve selected')}
														kind="primary"
														size="md"
														className="dbApproveList wire round white mt-1 mb-1 t-6"
														onClick={() => core.saveQBOStatus(1)} />
													<Button
														text={_.GetLabel('Skip selected')}
														kind="primary"
														size="md"
														className="dbApproveList wire round white mt-1 mb-1 t-6 "
														onClick={() => core.saveQBOStatus(2)} />
												</div>
											</div>
										{/if}
										<DataGrid
											search
											sortable
											kind="minimal"
											dynamicHeaders={[
												$TransactionsInterface.data.quickBooks.requestQboStatus == eApproveStatus.Pending ? { text: '', component: 'CheckboxBasic', class: 'w2' } : null,
												{ text: _.GetLabel('Date') },
												{ text: _.GetLabel('Type') },
												{ text: _.GetLabel('Description') },
												{ text: _.GetLabel('Recipient') },
												{ text: _.GetLabel('Vendor') },
												{ text: _.GetLabel('Category') },
												{ text: _.GetLabel('Synced') },
												{ text: _.GetLabel('Amount') },
												$TransactionsInterface.data.quickBooks.requestQboStatus == eApproveStatus.Pending ? { text: '', class: 'action' } : null,
											]}
											bind:sortingID={$TransactionsInterface.data.quickBooks.sortColumn}
											bind:sortDecending={$TransactionsInterface.data.quickBooks.sortDecending}
											on:sorted={() => core.search(3)}
											on:check={() => {
												core.checkAllRows(true);
											}}
											on:uncheck={() => {
												core.checkAllRows(false);
											}}>
											<VirtualList
												itemClass="ffff"
												activeItemClass="ffff2"
												className="g-r c-p"
												topElementClass="g-r"
												bottomElementClass="g-r"
												items={$TransactionsInterface.data.quickBooks.transactions}
												extraLoadOffset={700}
												let:item
												let:index>
												<div class="ffff g-r c-p">
													{#if $TransactionsInterface.data.quickBooks.requestQboStatus == eApproveStatus.Pending}
														<div class="g-c align-vm text-center">
															<CheckboxBasic bind:checked={$TransactionsInterface.data.quickBooks.checkedRows[index]['checked']} size={18} />
														</div>
													{/if}
													<div class="g-c align-vm text-center">
														{FormatString.Date(item.dt)}
													</div>
													<div class="g-c align-vm text-center">
														{item.type}
													</div>
													<div class="g-c align-vm text-center">
														{item.description}
													</div>
													<div class="g-c align-vm text-center">
														{item.recipient}
													</div>
													<div class="g-c align-vm text-center">
														{item.vendor}
													</div>
													<div class="g-c align-vm text-center">
														{item.category}
													</div>
													<div class="g-c align-vm text-center">
														{FormatString.Date(item.synced)}
													</div>
													<div class="g-c align-vm text-center">
														{item.amount}
													</div>
													{#if $TransactionsInterface.data.quickBooks.requestQboStatus == eApproveStatus.Pending}
														<div class="g-c align-vm text-center action">
															<Button
																text={_.GetLabel('Approve')}
																kind="primary"
																size="sm"
																className="btn-w2 btn-glow trans_acBtn mw100"
																onClick={() => core.saveQBOStatus(1, item.id)} />
														</div>
													{/if}
												</div>
											</VirtualList>
										</DataGrid>
									</div>
								{/if}
							</div>
						</div>
					</div>
				</div>
			{:else}
				<ActivityLoader />
			{/if}
		</div>
	</div>
	<ModalHandler title="Edit Note" type="Modal" on:submit={() => core.saveTransaction()} on:close={() => core.closeModal()} bind:open={$TransactionsInterface.modal.open} actionText="Confirm">
		<div class="px-4">
			<Input type="text" label="Note" bind:value={$TransactionsInterface.modal.notes} />
		</div>
	</ModalHandler>
</Boundary>
