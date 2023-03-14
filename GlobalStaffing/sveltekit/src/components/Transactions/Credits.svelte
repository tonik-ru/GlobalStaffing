<script lang="ts">
	import { Input, Button, Context, Dropdown, Progress, DataGrid, Daterange, SectionReveal, Label } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import { device } from '../../services/utilities/general';
	import _ from '../../services/utilities/languages';
	import { Transactions, TransactionsInterface } from './services';
	import { ReportsInterface } from '../Reports/services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { Regex } from '../../services/utilities/regex';
	import { cTransactionType, eAccountType } from '../../services/misc/types';

	const core = new Transactions();

	let advanced = $device.desktop ? true : false;
	const _eAccountType = eAccountType;
	const getETransactionType = (item: any) => {
		return cTransactionType[item.type as tCTransactionTypeKeys];
	};
</script>

<div class="maxW70 mmaxW100">
	<div class="row">
		<div class="col col-12 col-md-4 mb-2">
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
		<div class="col col-12 col-md-4 mb-2">
			<Daterange label="Date Range" bind:startDate={$TransactionsInterface.ui.minTxtDebitDate} bind:endDate={$TransactionsInterface.ui.maxTxtDebitDate} preset="last 30 days" />
			<!-- maxDate={new Date()} -->
		</div>

		<div class="col col-12 col-md-4 mb-2">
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
			/>
		</div>
	</div>
	<SectionReveal bind:reveal={advanced} preventHide={$device.desktop}>
		<div class="row">
			<div class="col col-12 col-md-4 mb-2">
				<Dropdown
					label={_.GetLabel('Vendor')}
					id="cboProfile"
					search
					itemsConstructor="text:name,value:id"
					items={[{ name: 'Any', id: '' }, ...$TransactionsInterface.data.profiles]}
					bind:selectedValue={$TransactionsInterface.ui.cboProfile}
				/>
			</div>
			<div class="col col-12 col-md-4 mb-2">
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
			<div class="col col-12 col-md-4 mb-2">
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

<!-- {#if $device.mobile}
	<Button text={'Advanced Filters'} kind="default" icon={isShown ? 'close' : 'add-plus'} size="sm" className="mb-3 mt-1 mw100" onClick={() => (isShown = !isShown)} />
{/if} -->
<Button text="Show Activity" kind="primary" size="lg" className="btn-w2 btn-glow trans_acBtn mw100 my-3" onClick={() => core.search(2)} />

<div class="my-3">
	{#if $TransactionsInterface.ui.resultsLoading}
		<ActivityLoader />
	{:else if $TransactionsInterface.data.debit.transactions.length === 0}
		{#if $TransactionsInterface.data.debit.searched}
			<h6 class="w100 db text-center mt-3">{_.GetLabel('No records were found')}</h6>
		{/if}
	{:else}
		<div class="d-flex ai-c gap-4 mb-2">
			<div class="d-flex flex-column gap-1 ai-c">
				<Label text={_.GetLabel('Transactions')} className="mb-0" />
				<h5>{$TransactionsInterface.data.debit.totalTransactions}</h5>
			</div>
			{#if $TransactionsInterface.data.debit.searchSource != 'all'}
				<div class="d-flex flex-column gap-1 ai-c">
					<Label text={_.GetLabel('Credits')} className="mb-0" />
					<h5>{FormatString.Currency($TransactionsInterface.data.debit.totalCredits)}</h5>
				</div>

				<div class="d-flex flex-column gap-1 ai-c">
					<Label text={_.GetLabel('Debits')} className="mb-0" />
					<h5 class="trans_res_value">{FormatString.Currency($TransactionsInterface.data.debit.totalDebits)}</h5>
				</div>
				{#if $TransactionsInterface.data.debit.pendingRefund}
					<div class="d-flex flex-column gap-1 ai-c">
						<Label text={_.GetLabel('Pending Refund')} className="mb-0" />
						<h5 class="trans_res_value">{FormatString.Currency($TransactionsInterface.data.debit.pendingRefund)}</h5>
					</div>
				{/if}
			{/if}

			{#if $TransactionsInterface.ui.accountType !== _eAccountType.DebitCard}
				<div class="d-flex ms-auto ai-e gap-1">
					<Dropdown
						className="wfc"
						bind:selectedValue={$ReportsInterface.reports.downloadType}
						items={[
							{ text: 'CSV', value: 3 },
							{ text: 'PDF', value: 2 },
							{ text: 'Tab', value: 4 },
							{ text: 'Excel', value: 5 }
						]}
					/>
					<Button text={_.GetLabel('Download')} size="lg" kind="default" onClick={() => core.dl()} />
				</div>
			{/if}
		</div>

		<DataGrid search dynamicHeaders={$TransactionsInterface.data.debit.gridHeaders} mobileFlex={false} tabletColumnsIndex="0,1,2,3,4,5,11" mobileColumnsIndex="0,1,2,11">
			{#each $TransactionsInterface.data.debit.transactions as item}
				<div class="g-r">
					{#if !$TransactionsInterface.data.debit.gridByAccountType || $TransactionsInterface.data.debit.gridByAccountType == 1 || $TransactionsInterface.data.debit.gridByAccountType == 2 || $TransactionsInterface.data.debit.gridByAccountType == 3}
						<div class="g-c">
							{FormatString.Date(item.createDate)}
						</div>

						<div class="g-c">
							{#if item.type !== 9 && item.toWalletBB && !item.toWalletBB.startsWith('card:') && !item.toWalletBB.startsWith('DebitCard:')}
								{getETransactionType(item)}
								<br />
								( {item.toWalletBB.slice(-4)} )
							{:else}
								{getETransactionType(item)}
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
									<Button text={_.GetLabel('Cancel Payment')} kind="default" size="xxs" className="round p-1 as-s btn-w1" icon="close" iconSize={8} onClick={() => core.cancelTransaction(item.ID)} />
								{/if}
							</div>
						</div>
						<div class="g-c">-{FormatString.Currency(item.fromAmountFiat)}</div>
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
									item.destinationBlockchainURL ? { text: 'Destination Wallet', onClick: () => window.open(item.destinationBlockchainURL, '_blank') } : null
								]}
							>
								<span class="gs_cm_title d-flex ai-c w100">ID: {item.ID}</span>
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
