<script lang="ts">
	import { Input, Button, Context, Dropdown, Progress, Grid, TicketsGrid, SectionReveal, Label, Text, Currency, Daterange, VirtualList } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { device } from '$lib/services/utilities/general';
	import _ from '$lib/services/utilities/languages';
	import { Transactions, TransactionsInterface, transactionDetailsInit } from './services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { Regex } from '$lib/services/utilities/regex';
	import { cTransactionType, eAccountType } from '$lib/services/misc/types';
	import { goto } from '$app/navigation';
	import ActivityDetails from './ActivityDetails.svelte';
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
		if (target.classList.contains('bbContext') || target.closest('.bbContext') || target.classList.contains('btn') || target.closest('.btn')) return;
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
</script>

<div class="maxW70 mmaxW100">
	<div class="row g-2">
		<div class="col col-12 col-lg-4 mb-2">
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
					{ text: 'AutoPay', value: '6' },
					{ text: 'Transfer', value: '9' },
					{ text: 'Unknown', value: '0' },
					{ text: 'Vendor', value: '5' }
				]}
				bind:selectedValue={$TransactionsInterface.ui.cboType}
			/>
		</div>
		<div class="col col-12 col-lg-4 mb-2">
			<Daterange label="Date Range" bind:startDate={$TransactionsInterface.ui.minTxtDebitDate} bind:endDate={$TransactionsInterface.ui.maxTxtDebitDate} preset="last 30 days" />
		</div>

		<div class="col col-12 col-lg-4 mb-2">
			<Input
				type="text"
				preventPattern={Regex.digitsOnly()}
				inputmode="numeric"
				id="txtID"
				size="lg"
				label={_.GetLabel('ID')}
				autocomplete="off"
				placeholder={_.GetLabel('pTranID')}
				bind:value={$TransactionsInterface.ui.txtID}
				on:enterKey={() => core.search(2)}
			/>
		</div>
	</div>
	<SectionReveal bind:reveal={advanced} preventHide={$device.desktop} text="Additional Filters">
		<div class="row g-2">
			<div class="col col-12 col-lg-4 mb-2">
				<Dropdown
					label={_.GetLabel('Vendor')}
					id="cboProfile"
					search
					itemsConstructor="text:name,value:id"
					items={[{ name: 'Any', id: '' }, ...$TransactionsInterface.profiles]}
					bind:selectedValue={$TransactionsInterface.ui.cboProfile}
				/>
			</div>
			<div class="col col-12 col-lg-4 mb-2">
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
						{ text: 'Waiting admin confirmation', value: '-1' }
					]}
					bind:selectedValue={$TransactionsInterface.ui.cboStatus}
				/>
			</div>
			<div class="col col-12 col-lg-4 mb-2">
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
			</div>
		</div>
	</SectionReveal>
</div>

<Button text="Show Activity" kind="primary" size="md" className="btn-w2 btn-glow trans_acBtn mw100 my-3" onClick={() => core.search(2)} />

<div class="my-3">
	{#if $TransactionsInterface.ui.resultsLoading}
		<ActivityLoader />
	{:else if $TransactionsInterface.debitTransactions.length === 0}
		{#if $TransactionsInterface.debit.searched}
			<h6 class="w100 db text-center mt-3">{_.GetLabel('No records were found')}</h6>
		{/if}
	{:else}
		<div class="d-flex ai-c gap-4 mb-2">
			<div class="d-flex flex-column gap-1 ai-c">
				<Label text={_.GetLabel('Transactions')} className="mb-0" />
				<h5>{$TransactionsInterface.debit.totalTransactions}</h5>
			</div>
			{#if $TransactionsInterface.debit.searchSource != 'all'}
				<div class="d-flex flex-column gap-1 ai-c">
					<Label text={_.GetLabel('Credits')} className="mb-0" />
					<h5>{FormatString.Currency($TransactionsInterface.debit.totalCredits)}</h5>
				</div>

				<div class="d-flex flex-column gap-1 ai-c">
					<Label text={_.GetLabel('Debits')} className="mb-0" />
					<h5 class="trans_res_value">{FormatString.Currency($TransactionsInterface.debit.totalDebits)}</h5>
				</div>
				{#if $TransactionsInterface.debit.pendingRefund}
					<div class="d-flex flex-column gap-1 ai-c">
						<Label text={_.GetLabel('Pending Refund')} className="mb-0" />
						<h5 class="trans_res_value">{FormatString.Currency($TransactionsInterface.debit.pendingRefund)}</h5>
					</div>
				{/if}
			{/if}

			{#if $TransactionsInterface.ui.accountType !== _eAccountType.DebitCard}
				<div class="d-flex ms-auto ai-e gap-1">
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
					<Button text="Go to reports" kind="default" onClick={() => goto('/backoffice/reports')} />
				</div>
			{/if}
		</div>

		<!-- <VirtualList
			container={$device.desktop ? 'body' : 'bba-content'}
			items={$TransactionsInterface.debitTransactions}
			height={0}
			itemSize={50}
			expandItemSize={$device.desktop ? 100 : 300}
			bind:this={vl}
		>
			<div slot="item" let:index let:style {style} let:item on:click={() => handleVLItemClick(index)}>
				{item.name}
				Letter: {index}, Row: #{index}
			</div>
			<div slot="expandItem" let:item let:index let:style {style}>
				<div style="display:block; width:100%; height:1000px; background:blue;">expanded</div>
			</div>
		</VirtualList> -->

		<!-- <TicketsGrid>
			{#each $TransactionsInterface.debitTransactions as item}
				<Ticket selectable onClick={(node) => handleActivityDetails(item, node)}>
					<div class="row g-0">
						<div class="col-4 d-flex flex-row gap-3">
							<span class="fs80 lh-sm">
								{@html FormatString.DateWithTime(item.createDate, true)}
							</span>
							<div class="d-flex flex-column gap-1">
								<span class="fs80 lh-1">
									{#if item.type !== 9 && item.toWalletBB && !item.toWalletBB.startsWith('card:') && !item.toWalletBB.startsWith('DebitCard:')}
										{getETransactionType(item)}
										( {item.toWalletBB.slice(-4)} )
									{:else}
										{getETransactionType(item)}
									{/if}
								</span>

								<span class="lh-1">
									{#if item.description !== ''}
										{#if item.agreement !== ''}
											{item.name}
											<br />
											<span class="muted smaller">{item.description}</span>
											<br />
											<span class="muted smaller">{item.agreement}</span>
										{:else}
											{item.name}
											<br />
											<span class="muted smaller">{item.description}</span>
										{/if}
									{:else if item.agreement !== ''}
										{item.name}
										<br />
										<span class="muted smaller">{item.agreement}</span>
									{:else}
										{item.name}
									{/if}
								</span>
							</div>
						</div>

						<div class="col-6">
							<div class="row">
								<div class="col-4">
									<div class="d-flex flex-column">
										{#if item.fromAmount && item.toAmount}
											<span class="db fs90">
												-{`${item.fromAmount} ${item.fromCoinCode}`}
											</span>
											<span class="db fs80 text-muted">
												{FormatString.Currency(item.fromAmountFiat)}
											</span>
										{:else}
											--
										{/if}
									</div>
								</div>
								<div class="col-4">
									<div class="d-flex flex-column">
										{#if item.fromAmount && item.toAmount}
											<span class="db fs90">
												{`${item.toAmount} ${item.toCoinCode}`}
											</span>
											<span class="db fs80 text-muted">
												{FormatString.Currency(item.toAmountFiat)}
											</span>
										{:else}
											--
										{/if}
									</div>
								</div>

								{#if $device.deviceSize !== 'xs'}
									<div class="col-4">
										<span class="">{FormatString.Currency(item.runningBalance)}</span>
									</div>
								{/if}
							</div>
						</div>

						<div class="col-1">
							<Text className="fs80" text={item.notes} cutAt={15} />
						</div>

						<div class="col-1">
							<div class="trans_status">
								<div class="d-flex flex-column wfc">
									<span class="db lh-sm fs75 text-muted">
										{item.processStateText}
									</span>
									{#if item.processState != 2 && item.processState != 3}
										<Progress className="trans_p_prog mb-1" progress={item.processState} confirmStatus={item.confirmStatus} />
									{/if}
								</div>
							</div>
						</div>
					</div>
				</Ticket>
			{/each}
		</TicketsGrid> -->

		<!-- <ActivityCreditsGrid items={$TransactionsInterface.debitTransactions} /> -->
		<Grid
			search
			searchItems={$TransactionsInterface.debitTransactions}
			bind:searchResultItems={searchFiltered}
			bind:searchString
			bind:isSearching
			dynamicHeaders={$TransactionsInterface.debitGridHeaders}
			componentClass={$device.desktop ? 'tlf' : ''}
			mobileFlex={false}
			tabletColumnsIndex="0,1,2,3,4,5,11"
			mobileColumnsIndex="0,1,2,11"
			allowToggle={false}
		>
			<VirtualList bind:this={vl} {items} extraLoadOffset={300} itemClass="ffff" activeItemClass="ffff2" className="g-r c-p" topElementClass="g-r" bottomElementClass="g-r" let:item let:index>
				<div role="button" tabindex="0" class="ffff g-r c-p" on:click={(node) => handleActivityDetails(item, node)} on:keyup={(node) => handleActivityDetails(item, node)}>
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
							<div class="d-flex flex-column lh-sm" style="max-width: 250px;">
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
							<div class="d-flex flex-column wfc">
								<span class="db lh-sm fs75 text-muted">
									{item.processStateText}
								</span>
								{#if item.processState != 2 && item.processState != 3}
									<Progress className="trans_p_prog mb-1" progress={item.processState} confirmStatus={item.confirmStatus} />
								{/if}
								{#if item.allowCancel}
									<Button
										text="Cancel"
										kind="default"
										size={10}
										className="d-inline-flex align-self-start mt-1 ha px-1 py-2 fs90 t-4"
										icon="close"
										iconSize={8}
										onClick={() => core.cancelTransaction(item.id)}
									/>
								{/if}
							</div>
						</div>

						<!-- From Amount column -->
						<div class="g-c trans_fromFiat">
							{#if item.fromAmount && item.toAmount}
								<span class="db fs90">
									<Currency amount={item.fromAmount} coinCode={item.fromCoinCode} />
								</span>
								<span class="db fs80">
									-{FormatString.Currency(item.fromAmountFiat)}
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
								<span class="db fs80">
									{FormatString.Currency(item.toAmountFiat)}
								</span>
							{:else}
								--
							{/if}
						</div>

						<!-- Balance column -->
						<div class="g-c trans_balance">
							{FormatString.Currency(item.runningBalance)}
						</div>

						<!-- Actions column -->
						<div class="g-c action text-end">
							<div class="d-flex ai-c jc-e">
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
									<span class="gs_cm_title d-flex ai-c w100">ID: {item.id}</span>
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

<ActivityDetails />
