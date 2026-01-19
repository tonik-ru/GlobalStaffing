<script lang="ts">
	import { Input, Button, Context, Dropdown, Progress, TicketsGrid, SectionReveal, Label, Text, Currency, AmountRange } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { device } from '$lib/services/utilities/general';
	import _ from '$lib/services/utilities/languages';
	import { Transactions, TransactionsInterface, transactionDetailsInit } from './services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { Regex } from '$lib/services/utilities/regex';
	import { cTransactionType, eAccountType, eSearchStatus, eSearchType } from '$lib/services/misc/types';
	import { goto } from '$app/navigation';
	import ActivityDetails from './ActivityDetails.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import TransactionStatus from './elements/TransactionStatus.svelte';
	import WalletsDropDown from './elements/WalletsDropDown.svelte';
	import Daterange from '../elements/Daterange.svelte';
	import GridVirtualUnframed from '$components/elements/DataGrid/GridVirtualUnframed.svelte';
	// import ActivityCreditsGrid from '$lib/components/Transactions/elements/ActivityCreditsGrid.svelte';
	const core = new Transactions();

	$: vlItemSize = $device.desktop ? 50 : 100;
	$: isStandardGrid =
		!$TransactionsInterface.debit.gridByAccountType ||
		$TransactionsInterface.debit.gridByAccountType == 1 ||
		$TransactionsInterface.debit.gridByAccountType == 2 ||
		$TransactionsInterface.debit.gridByAccountType == 3;

	let advanced = $device.desktop ? true : false;
	const _eAccountType = eAccountType;
	const getETransactionType = (item: any) => {
		return cTransactionType[item.type as Transactions.cTransactionTypeKeys];
	};

	$: items = Array.isArray($TransactionsInterface.debitTransactions) ? $TransactionsInterface.debitTransactions : [];
	const handleActivityDetails = (transaction) => {
		transactionDetailsInit(transaction.id);
	};
	const getActionItems = (item) => [
		{ text: _.GetLabel('Edit Note'), onClick: () => core.editNote(item.id, item.notes) },
		item.blockchainURL ? { text: _.GetLabel('Transaction Details'), onClick: () => window.open(item.blockchainURL, '_blank') } : null,
		item.externalPrivateInvoiceID ? { text: _.GetLabel('Receipt'), onClick: () => core.getReceipt(item.externalPrivateInvoiceID) } : null,
		item.externalPrivateInvoiceDetails ? { text: 'Details', onClick: () => core.getReceipt(item.externalPrivateInvoiceID, false) } : null,
		item.sourceBlockchainURL ? { text: _.GetLabel('Source Wallet'), onClick: () => window.open(item.sourceBlockchainURL, '_blank') } : null,
		item.destinationBlockchainURL ? { text: 'Destination Wallet', onClick: () => window.open(item.destinationBlockchainURL, '_blank') } : null
	];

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
		<GridVirtualUnframed
			search
			searchSize="sm"
			{items}
			headerItems={$TransactionsInterface.debitGridHeaders}
			itemHeight={$device.desktop ? vlItemSize : 85}
			showCheckboxes={false}
			enableReordering={false}
			enableResizing={false}
			sortable={true}
			showActionsColumn={isStandardGrid}
			actionsColumnWidth={50}
			rowClick={handleActivityDetails}
			toolbarClassName={$device.desktop ? '' : 'flex-col items-stretch'}
			toolBarSearchWrapperClassName={$device.desktop ? '' : 'w-full! max-w-full!'}
		>
			<div slot="toolbar-left">
				<div class="flex {$device.desktop ? 'flex-wrap' : 'w-full! justify-between'} items-center {$device.desktop ? 'gap-6' : 'gap-2'}">
					<div class="flex flex-col items-center gap-1">
						<Label text="Transactions" className="mb-0 {$device.desktop ? '' : 'fs75'}" />
						<h5 class={$device.desktop ? 'fs110' : 'fs85'}>{$TransactionsInterface.debit.totalTransactions}</h5>
					</div>
					{#if $TransactionsInterface.debit.searchSource != 'all'}
						

						<div class="flex flex-col items-center gap-1">
							<Label text={_.GetLabel('Credits')} className="mb-0 {$device.desktop ? '' : 'fs75'}" />
							<h5 class={$device.desktop ? 'fs110' : 'fs85'}>{FormatString.Currency($TransactionsInterface.debit.totalCredits)}</h5>
						</div>

						<div class="flex flex-col items-center gap-1">
							<Label text={_.GetLabel('Debits')} className="mb-0 {$device.desktop ? '' : 'fs75'}" />
							<h5 class="trans_res_value {$device.desktop ? 'fs110' : 'fs85'}">{FormatString.Currency($TransactionsInterface.debit.totalDebits)}</h5>
						</div>
						{#if $TransactionsInterface.debit.pendingRefund}
							<div class="flex flex-col items-center gap-1">
								<Label text={_.GetLabel('Pending Refund')} className="mb-0 {$device.desktop ? '' : 'fs75'}" />
								<h5 class="trans_res_value {$device.desktop ? 'fs110' : 'fs85'}">{FormatString.Currency($TransactionsInterface.debit.pendingRefund)}</h5>
							</div>
						{/if}

						<div class="flex flex-col items-center gap-1">
							<Label text="Start Balance" className="mb-0 {$device.desktop ? '' : 'fs75'}" />
							<h5 class={$device.desktop ? 'fs110' : 'fs85'}>{FormatString.Currency($TransactionsInterface.debit.startBalance)}</h5>
						</div>
						<div class="flex flex-col items-center gap-1">
							<Label text="End Balance" className="mb-0 {$device.desktop ? '' : 'fs75'}" />
							<h5 class={$device.desktop ? 'fs110' : 'fs85'}>{FormatString.Currency($TransactionsInterface.debit.endBalance)}</h5>
						</div>
					{/if}
				</div>
			</div>
			<div slot="toolbar-search-right">
				{#if $TransactionsInterface.ui.accountType !== _eAccountType.DebitCard}
					<div class="ms-auto flex items-end gap-1">
						<Button
							text={$device.desktop ? 'Go to reports' : 'Reports'}
							kind="default"
							size={$device.desktop ? 'sm' : 'sm'}
							className="{$device.desktop ? 'fs80 t-6' : 'fs75 t-5'} shrink-0"
							onClick={() => goto('/backoffice/reports')}
						/>
					</div>
				{/if}
			</div>
			<div slot="mobileCard" let:item>
				{#if item}
					<div class="flex w-full! flex-col gap-1">
						<div class="flex w-full! items-center justify-between gap-3">
							<span class="fs80 text-neutral nowrap min-w-[110px]">{FormatString.DateWithTime(item.createDate || item.dt)}</span>
							<TransactionStatus iconSize={12} textClass="fs80" transaction={item} mode="grid" className="min-w-0" minimal={true} />
						</div>
						<div class="flex w-full! items-start justify-between gap-2">
							<span class="fs90 min-w-0 flex-1 truncate">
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
							</span>
							{#if item.fromAmount}
								<span class="fs100 t-6 lh-sm ms-auto flex shrink-0 flex-col items-end">
									<Currency amount={item.fromAmount} coinCode={item.fromCoinCode} />
									<span class="fs80 t-4 text-neutral">{FormatString.Currency(item.fromAmountFiat, { approximate: true })}</span>
								</span>
							{/if}
						</div>
					</div>
				{/if}
			</div>
			<div slot="customCell" class="max-w-full" let:item let:header>
				{#if item}
					{#if header?.customCellID === 'type'}
						<div class="fs90 flex flex-col">
							<div class="fs80 text-neutral">{FormatString.DateWithTime(item.createDate)} | ID: {item.id}</div>
							<span class="lh-sm">
								{#if item.type !== 9 && item.toWalletBB && !item.toWalletBB.startsWith('card:') && !item.toWalletBB.startsWith('DebitCard:')}
									{getETransactionType(item)} ({item.toWalletBB.slice(-4)})
								{:else}
									{getETransactionType(item)}
								{/if}
							</span>
						</div>
					{:else if header?.customCellID === 'invoice'}
						<div class="trans_invoice">{item.invoice}</div>
					{:else if header?.customCellID === 'po'}
						<div class="trans_po">{item.po}</div>
					{:else if header?.customCellID === 'destination'}
						<div class="trans_desc fs90">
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
					{:else if header?.customCellID === 'status'}
						<div class="flex min-w-0 flex-col overflow-hidden">
							<span class="flex w-full! min-w-0 items-center justify-between gap-1">
								{#if $device.desktop}
									<TransactionStatus iconSize={14} textClass="fs80" transaction={item} mode="grid" className="min-w-0 overflow-hidden" />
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
						</div>
					{:else if header?.customCellID === 'sent'}
						<div class="trans_fromFiat">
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
					{:else if header?.customCellID === 'received'}
						<div class="trans_toFiat">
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
					{:else if header?.customCellID === 'balance'}
						<div class="trans_balance fs90">
							{FormatString.Currency(item.runningBalance)}
						</div>
					{:else if header?.customCellID === 'bankDate'}
						<div>{FormatString.Date(item.dt)}</div>
					{:else if header?.customCellID === 'bankType'}
						<div>{item.type}</div>
					{:else if header?.customCellID === 'bankName'}
						<div>{item.merchantName}</div>
					{:else if header?.customCellID === 'bankDescription'}
						<div>{item.desciption}</div>
					{:else if header?.customCellID === 'cardDate'}
						<div>{FormatString.Date(item.dt)}</div>
					{:else if header?.customCellID === 'cardType'}
						<div>{item.type}</div>
					{:else if header?.customCellID === 'cardName'}
						<div>{item.merchantName}</div>
					{:else if header?.customCellID === 'cardDescription'}
						<div>{item.desciption}</div>
					{:else if header?.customCellID === 'cardAmount'}
						<div>{FormatString.Currency(item.amount)}</div>
					{/if}
				{/if}
			</div>
			<div slot="actions" let:item>
				{#if $device.desktop}
					<div class="flex items-center justify-end">
						<Context className="hasTitle" title="{'Transaction ID: ' + item.id}" size={$device.desktop ? 'xs' : 'sm'} items={getActionItems(item)}></Context>
					</div>
				{/if}
			</div>
		</GridVirtualUnframed>
	{/if}
</div>
