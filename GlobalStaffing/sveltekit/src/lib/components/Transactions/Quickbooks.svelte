<script lang="ts">
	import { Button, Grid, CheckboxBasic } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import _ from '$lib/services/utilities/languages';
	import { Transactions, TransactionsInterface } from './services';
	import Dropdown from '../elements/Dropdown.svelte';
	import VirtualList from '../elements/VirtualList.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { eApproveStatus } from '$lib/services/misc/types';

	const core = new Transactions();

	const getCheckRowsCount = () => {
		return $TransactionsInterface.quickBooksCheckedRows.filter((item: any) => item.checked == true).length;
	};

	let searchString = '';
	let isSearching = false;
	$: items = Array.isArray($TransactionsInterface.quickBooksTransactions) ? $TransactionsInterface.quickBooksTransactions : [];
	$: searchFiltered = [] as any[];
	$: if (searchString && !isSearching) {
		items = searchFiltered;
	} else {
		items = Array.isArray($TransactionsInterface.quickBooksTransactions) ? $TransactionsInterface.quickBooksTransactions : [];
	}
</script>

<div class="maxW70 mmaxW100">
	<div class="row">
		<div class="col col-lg-4 col-12 mb-2">
			<Dropdown
				label={_.GetLabel('Status')}
				id="cboQBStatus"
				items={[
					{ text: 'Pending', value: '0' },
					{ text: 'Approved', value: '1' },
					{ text: 'Synced', value: '2' }
				]}
				bind:selectedValue={$TransactionsInterface.ui.cboQBStatus}
			/>
		</div>
	</div>
</div>

<Button text={_.GetLabel('Search')} kind="primary" size="md" className="btn-w2 my-3" onClick={() => core.search(3)} />

<div class="my-3">
	{#if $TransactionsInterface.ui.resultsLoading}
		<ActivityLoader />
	{:else if $TransactionsInterface.quickBooksTransactions.length === 0}
		{#if $TransactionsInterface.quickBooks.searched}
			<h6 class="!w-full db mt-3 text-center">{_.GetLabel('No records were found')}</h6>
		{/if}
	{:else}
		<div id="divResultDebit" class="trans_results mb-5">
			{#if getCheckRowsCount() > 0}
				<div class="trans_db_floatHdr borderRadius flex justify-between">
					<div class="fs120 mt-2">
						{getCheckRowsCount()} items selected
					</div>
					<div>
						<Button text={_.GetLabel('Approve selected')} kind="primary" size="md" className="dbApproveList wire round white mt-1 mb-1 t-6" onClick={() => core.saveQBOStatus(1)} />
						<Button text={_.GetLabel('Skip selected')} kind="primary" size="md" className="dbApproveList wire round white mt-1 mb-1 t-6 " onClick={() => core.saveQBOStatus(2)} />
					</div>
				</div>
			{/if}
			<Grid
				search
				searchItems={$TransactionsInterface.quickBooksTransactions}
				bind:searchResultItems={searchFiltered}
				bind:searchString
				bind:isSearching
				sortable
				kind="minimal"
				headerItems={[
					$TransactionsInterface.quickBooks.requestQboStatus == eApproveStatus.Pending ? { text: '', component: 'CheckboxBasic', class: 'w2' } : null,
					{ text: _.GetLabel('Date') },
					{ text: _.GetLabel('Type') },
					{ text: _.GetLabel('Description') },
					{ text: _.GetLabel('Recipient') },
					{ text: _.GetLabel('Vendor') },
					{ text: _.GetLabel('Category') },
					{ text: _.GetLabel('Synced') },
					{ text: _.GetLabel('Amount') },
					$TransactionsInterface.quickBooks.requestQboStatus == eApproveStatus.Pending ? { text: '', class: 'action' } : null
				]}
				bind:sortingID={$TransactionsInterface.quickBooks.sortColumn}
				bind:sortDecending={$TransactionsInterface.quickBooks.sortDecending}
				on:sorted={() => core.search(3)}
				on:check={() => {
					core.checkAllRows(true);
				}}
				on:uncheck={() => {
					core.checkAllRows(false);
				}}
			>
				<VirtualList itemClass="ffff" activeItemClass="ffff2" className="g-r c-p" topElementClass="g-r" bottomElementClass="g-r" {items} extraLoadOffset={700} let:item let:index>
					<div class="ffff g-r c-p">
						{#if $TransactionsInterface.quickBooks.requestQboStatus == eApproveStatus.Pending}
							<div class="g-c align-vm text-center">
								<CheckboxBasic bind:checked={$TransactionsInterface.quickBooksCheckedRows[index]['checked']} size={18} />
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
						{#if $TransactionsInterface.quickBooks.requestQboStatus == eApproveStatus.Pending}
							<div class="g-c align-vm action text-center">
								<Button text={_.GetLabel('Approve')} kind="primary" size="sm" className="btn-w2 btn-glow trans_acBtn mw100" onClick={() => core.saveQBOStatus(1, item.id)} />
							</div>
						{/if}
					</div>
				</VirtualList>
			</Grid>
		</div>
	{/if}
</div>
