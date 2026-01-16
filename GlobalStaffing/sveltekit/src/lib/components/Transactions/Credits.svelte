<script lang="ts">
	import { Input, Button, Context, Dropdown, Progress, Grid, TicketsGrid, SectionReveal, Label, Text, Currency, AmountRange, VirtualList } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { device } from '$lib/services/utilities/general';
	import _ from '$lib/services/utilities/languages';
	import { Transactions, TransactionsInterface, transactionDetailsInit } from './services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { Regex } from '$lib/services/utilities/regex';
	import { cTransactionType, eAccountType, eSearchStatus, eSearchType } from '$lib/services/misc/types';
	import { goto } from '$app/navigation';
	import ActivityDetails from './ActivityDetails.svelte';
	import { validateClickableTargets } from '$lib/services/utilities/validate';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import TransactionStatus from './elements/TransactionStatus.svelte';
	import WalletsDropDown from './elements/WalletsDropDown.svelte';
	import Daterange from '../elements/Daterange.svelte';
	// import ActivityCreditsGrid from '$lib/components/Transactions/elements/ActivityCreditsGrid.svelte';
	const core = new Transactions();

	let vl;
	$: vlItemSize = $device.desktop ? 50 : 100;

	let advanced = $device.desktop ? true : false;
	const _eAccountType = eAccountType;
	const getETransactionType = (item: any) => {
		return cTransactionType[item.type as Transactions.cTransactionTypeKeys];
	};

	const handleActivityDetails = (transaction, node) => {
		const target = node.target;

		if (target.classList.contains('bbContext') || target.closest('.bbContext') || target.classList.contains('btn') || target.closest('.btn') || !validateClickableTargets(target)) return;
		transactionDetailsInit(transaction.id);
	};

	const handleVLItemClick = (index) => {
		vl?.onClick(index);
	};

	let searchString = '';
	let isSearching = false;
	$: items = Array.isArray($TransactionsInterface.debitTransactions) ? $TransactionsInterface.debitTransactions : [];
	$: searchFiltered = [] as any[];
	$: if (searchString && !isSearching) {
		items = searchFiltered;
	} else {
		items = Array.isArray($TransactionsInterface.debitTransactions) ? $TransactionsInterface.debitTransactions : [];
	}

	const searchStatusItems = [
		{ text: 'Any', value: eSearchStatus.None },
		...Object.entries(eSearchStatus)
			.filter(([, value]) => typeof value === 'number' && value !== eSearchStatus.None)
			.map(([key, value]) => ({
				text: key.replace(/([a-z])([A-Z])/g, '$1 $2'),
				value: String(value)
			}))
	];

	const searchTypeItems = [
		{ text: 'Any', value: '' },
		...Object.entries(eSearchType)
			.filter(([, value]) => typeof value === 'number' && value !== eSearchType.None)
			.map(([key, value]) => ({
				text: key.replace(/([a-z])([A-Z])/g, '$1 $2'),
				value: String(value)
			}))
	];
</script>

<div class="mb-4 w-full!" style="max-width:1000px;">
	<div class="row g-2">
		<div class="col col-lg-4 col-12">
			<Dropdown label={_.GetLabel('Type')} size="sm" search items={searchTypeItems} bind:selectedValue={$TransactionsInterface.ui.cboType} />
		</div>
		<div class="col col-lg-4 col-12">
			<Daterange label="Date Range" size="sm" bind:startDate={$TransactionsInterface.ui.minTxtDebitDate} bind:endDate={$TransactionsInterface.ui.maxTxtDebitDate} preset="last 30 days" />
		</div>

		<div class="col col-lg-4 col-12">
			<AmountRange
				label="Amount Range"
				size="sm"
				format="currency"
				selectAllOnFocus
				bind:startAmount={$TransactionsInterface.ui.minFiatAmount}
				bind:endAmount={$TransactionsInterface.ui.maxFiatAmount}
			/>
		</div>
		<SectionReveal bind:reveal={advanced} preventHide={$device.desktop} text="Additional Filters">
			<div class="row g-2">
				<div class="col col-lg-4 col-12">
					<Input
						size="sm"
						type="text"
						preventPattern={Regex.digitsOnly()}
						inputmode="numeric"
						id="txtID"
						label={_.GetLabel('ID')}
						autocomplete="off"
						placeholder={_.GetLabel('pTranID')}
						bind:value={$TransactionsInterface.ui.txtID}
						on:enterKey={() => core.search(2)}
					/>
				</div>
				<div class="col col-lg-4 col-12">
					<Dropdown
						label={_.GetLabel('Vendor')}
						size="sm"
						id="cboProfile"
						dropdownMinWidth={400}
						search
						itemsConstructor="text:name,value:id"
						items={[{ name: 'Any', id: '' }, ...$TransactionsInterface.recipients.filter((p) => !p._hidden)]}
						bind:selectedValue={$TransactionsInterface.ui.receipientID}
					>
						<svelte:fragment slot="dropdownItem" let:item>
							{#if item}
								<div class="flex flex-col items-start gap-1">
									<div class="fs90 flex w-full! flex-1 flex-row items-center justify-start gap-1">
										{item.name}
									</div>
									{#if item['profilesFull'] && Array.isArray(item['profilesFull']) && item['profilesFull'].length > 0}
										<div class="flex flex-row items-center justify-start gap-1">
											{#each item['profilesFull'] as profile}
												{#if profile.active && profile.toAddress}
													<div class="fs75 t-5 flex flex-row items-start justify-start gap-1">
														<span class="b-r bg-default b-1 b-light lh-1 flex flex-row items-center justify-start gap-1 p-1">
															<SvgIcon size={9} showCoinCode={false} coinCode={profile.toCoinCode} />
															{profile?.toAddress?.slice(-4)}
														</span>
													</div>
													<span class="fs75 hidden">
														{item['toAddress']}
													</span>
												{/if}
											{/each}
										</div>
									{/if}
								</div>
							{/if}
						</svelte:fragment>
					</Dropdown>
				</div>
				<div class="col col-lg-4 col-12">
					<Dropdown label={_.GetLabel('Status')} size="sm" id="cboStatus" search items={searchStatusItems} bind:selectedValue={$TransactionsInterface.ui.cboStatus} />
				</div>
				<!-- <div class="col col-lg-4 col-12 mb-2">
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
									{ text: 'Pending Public', value: '6' }
								]}
								bind:selectedValue={$TransactionsInterface.ui.cboInvoice}
							/>
						</div> -->
			</div>
		</SectionReveal>
	</div>
</div>

<div>
	<Button
		text="Show Activity"
		validate="bbContentPanel"
		kind="primary"
		size={$device.desktop ? 'md' : 'lg'}
		className="btn-w2  {$device.desktop ? 'mt-2' : 'mt-3 w-full!'}"
		onClick={() => core.search(2)}
	/>
</div>

<div class="mt-5 mb-3">
	{#if $TransactionsInterface.ui.resultsLoading}
		<ActivityLoader />
	{:else if $TransactionsInterface.debitTransactions.length === 0}
		{#if $TransactionsInterface.debit.searched}
			<div class="bg-frame b-r ss b-1 b-light flex flex-col items-center gap-1 p-4">
				<h6 class="db fs110 m0 p0 w-full! text-center">{_.GetLabel('No records were found')}</h6>
			</div>
		{/if}
	{:else}
		<Grid
			search
			searchItems={$TransactionsInterface.debitTransactions}
			searchSize="sm"
			bind:searchResultItems={searchFiltered}
			bind:searchString
			bind:isSearching
			headerItems={$TransactionsInterface.debitGridHeaders}
			componentClass={$device.desktop ? 'tlf' : ''}
			modeMobile="table"
			tabletColumnsIndex="0,1,2,3,4,5,11"
			mobileColumnsIndex="0,1,2,11"
			allowToggle={false}
			highlightSameValueOnHover
			fixColWidths
		>
			<div slot="toolbar-left">
				<div class="flex flex-wrap items-center {$device.desktop ? 'gap-6' : 'gap-3'}">
					<div class="flex flex-col items-center gap-1">
						<Label text="Transactions" className="mb-0 {$device.desktop ? '' : 'fs85'}" />
						<h5 class={$device.desktop ? '' : 'fs95'}>{$TransactionsInterface.debit.totalTransactions}</h5>
					</div>
					{#if $TransactionsInterface.debit.searchSource != 'all'}
						<div class="flex flex-col items-center gap-1">
							<Label text={_.GetLabel('Credits')} className="mb-0 {$device.desktop ? '' : 'fs85'}" />
							<h5 class={$device.desktop ? '' : 'fs95'}>{FormatString.Currency($TransactionsInterface.debit.totalCredits)}</h5>
						</div>

						<div class="flex flex-col items-center gap-1">
							<Label text={_.GetLabel('Debits')} className="mb-0 {$device.desktop ? '' : 'fs85'}" />
							<h5 class="trans_res_value {$device.desktop ? '' : 'fs95'}">{FormatString.Currency($TransactionsInterface.debit.totalDebits)}</h5>
						</div>
						{#if $TransactionsInterface.debit.pendingRefund}
							<div class="flex flex-col items-center gap-1">
								<Label text={_.GetLabel('Pending Refund')} className="mb-0 {$device.desktop ? '' : 'fs85'}" />
								<h5 class="trans_res_value {$device.desktop ? '' : 'fs95'}">{FormatString.Currency($TransactionsInterface.debit.pendingRefund)}</h5>
							</div>
						{/if}
					{/if}
				</div>
			</div>
			<div slot="toolbar-right">
				{#if $TransactionsInterface.ui.accountType !== _eAccountType.DebitCard}
					<div class="ms-auto flex items-end gap-1">
						<!-- <Dropdown
								className="wfc"
								bind:selectedValue={$ReportsInterface.reports.downloadType}
								items={[
									{ text: 'CSV', value: 3 },
									{ text: 'PDF', value: 2 },
									{ text: 'Tab', value: 4 },
									{ text: 'Excel', value: 5 }
								]}
							/>
							<Button text={_.GetLabel('Download')} size="lg" kind="default" onClick={() => core.dl()}  /> -->
						<Button text="Go to reports" kind="default" size="sm" className="fs80 t-6" onClick={() => goto('/backoffice/reports')} />
					</div>
				{/if}
			</div>
			<VirtualList bind:this={vl} {items} extraLoadOffset={300} itemClass="ffff" activeItemClass="ffff2" className="g-r c-p" topElementClass="g-r" bottomElementClass="g-r" let:item let:index>
				<div role="button" tabindex="0" class="ffff g-r c-p" on:click={(node) => handleActivityDetails(item, node)} on:keyup={(node) => node.key === 'Enter' && handleActivityDetails(item, node)}>
					{#if !$TransactionsInterface.debit.gridByAccountType || $TransactionsInterface.debit.gridByAccountType == 1 || $TransactionsInterface.debit.gridByAccountType == 2 || $TransactionsInterface.debit.gridByAccountType == 3}
						<div class="g-c trans_name fs90">
							<div class="fs80">
								{FormatString.DateWithTime(item.createDate)}
							</div>

							<span class="lh-sm db">
								{#if item.type !== 9 && item.toWalletBB && !item.toWalletBB.startsWith('card:') && !item.toWalletBB.startsWith('DebitCard:')}
									{getETransactionType(item)} ({item.toWalletBB.slice(-4)})
								{:else}
									{getETransactionType(item)}
								{/if}
							</span>
						</div>

						{#if $TransactionsInterface.debit.headerRules.showInvoice}
							<div class="g-c trans_invoice">{item.invoice}</div>
						{/if}
						{#if $TransactionsInterface.debit.headerRules.showPO}
							<div class="g-c trans_po">{item.po}</div>
						{/if}

						<!-- Description column -->
						<div class="g-c trans_desc fs90">
							<div class="lh-sm flex flex-col" style="max-width: 250px;">
								{#if item.description !== ''}
									{#if item.agreement !== ''}
										{item.name}
										<span class="muted smaller">{item.description}</span>
										<span class="muted smaller">{item.agreement}</span>
									{:else}
										{item.name}
										<span class="muted smaller">{item.description}</span>
									{/if}
								{:else if item.agreement !== ''}
									{item.name}
									<span class="muted smaller">{item.agreement}</span>
								{:else}
									{item.name}
								{/if}

								{#if item.notes}
									<div class="trans_note fs90">Note: <Text text={item.notes} cutAt={11} /></div>
								{/if}
							</div>
						</div>

						<!-- Status column -->
						<div class="g-c trans_status">
							<div class="flex flex-col">
								<span class="flex w-full! items-center justify-between gap-1">
									{#if $device.desktop}
										<TransactionStatus iconSize={14} textClass="fs80" transaction={item} mode="grid" />
										{#if item.allowCancel}
											<Button
												kind="default wire"
												tip="Cancel TX {item.id}"
												size={18}
												className="inline-flex self-start ha px-1 py-2"
												icon="close"
												iconSize={11}
												onClick={() => core.cancelTransaction(item.id)}
											/>
										{/if}
									{:else if item.processState != 2 && item.processState != 3}
										<Progress className="trans_p_prog mb-1" progress={item.processState} confirmStatus={item.confirmStatus} />
									{/if}
								</span>

								<!-- {#if item.processState != 2 && item.processState != 3}
									<Progress className="trans_p_prog mb-1" progress={item.processState} confirmStatus={item.confirmStatus} />
								{/if} -->
								<!-- {#if item.allowCancel}
									<Button
										text="Cancel"
										kind="default wire"
										size={16}
										className="inline-flex self-start mt-1 ha px-1 py-2 fs85 t-5"
										icon="close"
										iconSize={8}
										iconSizeH={6}
										onClick={() => core.cancelTransaction(item.id)}
									/>
								{/if} -->
							</div>
						</div>

						<!-- From Amount column -->
						<div class="g-c trans_fromFiat">
							{#if item.fromAmount && item.toAmount}
								<span class="db fs90">
									<Currency amount={item.fromAmount} coinCode={item.fromCoinCode} />
								</span>
								<span class="db fs80 text-neutral">
									≈{FormatString.Currency(item.fromAmountFiat)}
								</span>
							{:else}
								--
							{/if}
						</div>

						<!-- To Amount column -->
						<div class="g-c trans_toFiat">
							{#if item.fromAmount && item.toAmount}
								<span class="db fs90">
									<Currency amount={item.toAmount} coinCode={item.toCoinCode} />
								</span>
								<span class="db fs80 text-neutral">
									≈{FormatString.Currency(item.toAmountFiat)}
								</span>
							{:else}
								--
							{/if}
						</div>

						<!-- Balance column -->
						<div class="g-c trans_balance fs90">
							{FormatString.Currency(item.runningBalance)}
						</div>

						<!-- Actions column -->
						<div class="g-c action text-right">
							<div class="flex items-center justify-end">
								<Context
									className="hasTitle"
									items={[
										{ text: _.GetLabel('Edit Note'), onClick: () => core.editNote(item.id, item.notes) },
										item.blockchainURL ? { text: _.GetLabel('Transaction Details'), onClick: () => window.open(item.blockchainURL, '_blank') } : null,
										item.externalPrivateInvoiceID ? { text: _.GetLabel('Receipt'), onClick: () => core.getReceipt(item.externalPrivateInvoiceID) } : null,
										item.externalPrivateInvoiceDetails ? { text: 'Details', onClick: () => core.getReceipt(item.externalPrivateInvoiceID, false) } : null,
										item.sourceBlockchainURL ? { text: _.GetLabel('Source Wallet'), onClick: () => window.open(item.sourceBlockchainURL, '_blank') } : null,
										item.destinationBlockchainURL ? { text: 'Destination Wallet', onClick: () => window.open(item.destinationBlockchainURL, '_blank') } : null
									]}
								>
									<span class="gs_cm_title flex w-full! items-center">Transaction ID: {item.id}</span>
								</Context>
							</div>
						</div>
					{:else if $TransactionsInterface.debit.gridByAccountType == 6}
						<div class="g-c">{FormatString.Date(item.dt)}</div>
						<div class="g-c">{item.type}</div>
						<div class="g-c">{item.merchantName}</div>
						<div class="g-c">{item.desciption}</div>
						<div class="g-c">{FormatString.Currency(item.amount)}</div>
					{/if}
				</div>
			</VirtualList>
		</Grid>
	{/if}
</div>
