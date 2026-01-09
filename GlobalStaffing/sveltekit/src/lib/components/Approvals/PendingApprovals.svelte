<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { pendingApprovalsInterface, PendingApprovals, itemsOrder } from './services';
	import { FormatString } from '$services/utilities/format';
	import { device } from '$services/utilities/general';
	import { transactionDetailsInit } from '$components/Transactions/services';
	import { accountsIncludingSub } from '$services/utilities/stores';

	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Context from '$elements/Context.svelte';
	import Checkbox from '$elements/Checkbox.svelte';
	import GridVirtual from '$elements/DataGrid/GridVirtual.svelte';
	import GridVirtualCell from '$elements/DataGrid/GridVirtualCell.svelte';
	import Button from '$elements/Button.svelte';
	import CellContentProcessor from '$elements/DataGrid/CellContentProcessor.svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import Search from '$elements/Search.svelte';

	const core = new PendingApprovals();
	let isMounted = false;
	let items: any[] = [];
	let searchString: string = '';
	onMount(async () => {
		await core.init();
		items = $pendingApprovalsInterface.pendingTransactionApprovals;
		isMounted = true;
	});

	onDestroy(() => {});

	const applyFilters = () => {
		items = core.applyFilters();
	};

	const hasActiveFilters = () => Object.values($pendingApprovalsInterface.selectedFilters).some((v) => v);

	const toggleItemCheck = (item: any) => {
		item._checked = !item._checked;
		items = [...items];
	};

	const filterItemsBySearch = (list: any[], query: string) => {
		if (!query) return list;
		const q = query.toLowerCase();
		return list.filter(
			(item) =>
				String(item.transactionID).includes(q) ||
				item.source?.toLowerCase().includes(q) ||
				item.destination?.toLowerCase().includes(q) ||
				item.customer?.toLowerCase().includes(q) ||
				item.classification?.toLowerCase().includes(q)
		);
	};

	$: filteredItems = filterItemsBySearch(items, searchString);

	$: {
		$pendingApprovalsInterface.checked_pendingTransactionApprovals = items?.filter((i: any) => i._checked) ?? [];
		if ($pendingApprovalsInterface.key && !searchString && !hasActiveFilters()) {
			items = $pendingApprovalsInterface.pendingTransactionApprovals;
		}
	}
</script>

{#if isMounted}
	{#key $pendingApprovalsInterface.key}
		{#if $pendingApprovalsInterface.pendingTransactionApprovals.length}
			{#if $device.desktop}
				<GridVirtual
					search
					searchWrapperClassName="self-end flex flex-col! items-end gap-1"
					bind:items
					bind:searchString
					bind:itemsOrder={$itemsOrder}
					enableReordering={false}
					itemHeight={36}
					checkedKey="_checked"
					headerItems={$pendingApprovalsInterface.headers.transactions}
					itemRowClassName="fs85"
					toolbarClassName="px-3 py-2"
					actionsColumnWidth={50}
				>
					<div slot="toolbar-left" class="w-full!">
						<div class="flex w-full! flex-col gap-2">
							<div class="titleBar flex w-full! flex-row items-center justify-between gap-2">
								<div class="relative flex flex-col">
									<h7 class="m0 p0 jc-sb flex flex-row items-center gap-2">
										<span> Transactions </span>
										{#if $pendingApprovalsInterface.pendingTransactionApprovals.length}
											<span class="notificationDot">
												{$pendingApprovalsInterface.pendingTransactionApprovals.length}
											</span>
										{/if}
									</h7>
									<!-- {#if $pendingApprovalsInterface.checked_pendingTransactionApprovals.length}
										<span class="fs80 lh-1">Selected: {$pendingApprovalsInterface.checked_pendingTransactionApprovals.length}</span>
									{/if} -->
								</div>
							</div>
							{#if Object.keys($pendingApprovalsInterface.filters).length > 0}
								<div class="flex w-full! flex-wrap items-end gap-2">
									{#each Object.keys($pendingApprovalsInterface.filters) as filterId}
										{@const filterLabel = $pendingApprovalsInterface.headers.transactions.find((h) => h.id === filterId)?.text ?? filterId}
										<Dropdown
											label={filterLabel}
											labelClass="fs80 mb-1"
											size="xs"
											className="t-5"
											elementClass="fs90"
											width={140}
											dropdownMinWidth={300}
											items={$pendingApprovalsInterface.filters[filterId]}
											bind:selectedValue={$pendingApprovalsInterface.selectedFilters[filterId]}
											on:select={applyFilters}
										/>
									{/each}
								</div>
							{/if}
						</div>
					</div>

					<div slot="toolbar-search-above">
						<div class="flex flex-row items-center gap-2">
							{#if $pendingApprovalsInterface.checked_pendingTransactionApprovals.length}
								<div class="ms-auto flex items-center justify-center gap-1">
									<Button text="Approve ({$pendingApprovalsInterface.checked_pendingTransactionApprovals.length})" kind="primary" size="xs" className="btn-w2" onClick={() => core.approveBulkInit()} />
									<Button
										text="Reject ({$pendingApprovalsInterface.checked_pendingTransactionApprovals.length})"
										kind="default wire"
										size="xs"
										className="btn-w2"
										onClick={() => core.approveBulk(false)}
									/>
								</div>
							{/if}
						</div>
					</div>

					<svelte:fragment slot="customCell" let:header let:item>
						{#if header.customCellID === 'from'}
							<CellContentProcessor {item}>
								<div class="flex flex-col items-start justify-start overflow-visible">
									<div class="lh-sm flex w-full! items-center gap-1">
										{#if item.coldWallet}
											<SvgIcon icon="outline/key" className="text-danger flex-shrink-0" data-tippy="Requires Key: {item.accountID}-{item.accountName}" size={10} />
										{/if}
										<span class="truncate">{item._accountDisplayName ?? item.accountName}</span>
									</div>
									<span class="fs85 text-neutral">Balance: {FormatString.Currency(item.sourceBalanceFiat, { approximate: true })}</span>
								</div>
							</CellContentProcessor>
						{/if}
					</svelte:fragment>

					<svelte:fragment slot="cell" let:header let:item>
						{#if header.id === 'id'}
							<CellContentProcessor {item}>
								<div class="flex flex-row items-center gap-1 truncate">
									{#if item.coldWallet}
										<SvgIcon icon="outline/key" className="text-danger" data-tippy="Requires Key: {item.accountID}-{item.accountName}" size={10} />
									{/if}
									<span>
										{item._accountDisplayName ?? item.accountName}
									</span>
								</div>
							</CellContentProcessor>
						{:else if header.id === 'createDate'}
							<span class="text-muted fs90 nowrap">
								{FormatString.DateWithTime(item.createDate)}
							</span>
						{:else if header.id === 'transactionID'}
							<div
								class="fs95 text-primary text-decoration-underline flex items-center gap-1"
								on:click={() => {
									transactionDetailsInit(item.transactionID, { approval: item });
								}}
								on:keyup={(e) => {
									if (e.key === 'Enter') {
										transactionDetailsInit(item.transactionID, { approval: item });
									}
								}}
								role="button"
								tabindex="0"
							>
								{item.transactionID}
								<SvgIcon icon="outline/square-rounded-arrow-right" className="text-neutral" size={12} />
							</div>
						{:else if header.id === 'amountFiat'}
							<span class="t-6 nowrap lh-sm flex flex-col items-start">
								{#if item.amountCoin < 0}
									DUST
								{:else}
									{FormatString.Currency(item.amountCoin, { currency: item.coinCode, forceCrypto: true })}
									<span class="t-4 text-muted fs90">≈{FormatString.Currency(item.amountFiat)}</span>
								{/if}
							</span>
						{:else}
							<GridVirtualCell {item} {header} />
						{/if}
					</svelte:fragment>
					<svelte:fragment slot="actions" let:item>
						<Context
							sizeX={30}
							sizeY={20}
							round={false}
							items={[
								{ text: 'Approve', onClick: () => core.approve(true, item) },
								{ text: 'Reject', onClick: () => core.approve(false, item) }
							]}
						/>
					</svelte:fragment>
				</GridVirtual>
			{:else}
				<!-- MOBILE VIEW -->
				<div class="flex w-full! flex-col gap-3 p-3">
					<div class="flex w-full! flex-col gap-3">
						<div class="flex w-full! items-center justify-between gap-2">
							<div class="flex flex-col">
								<h7 class="m0 p0 flex items-center gap-2">
									<span>Transactions</span>
									{#if $pendingApprovalsInterface.pendingTransactionApprovals.length}
										<span class="notificationDot">{$pendingApprovalsInterface.pendingTransactionApprovals.length}</span>
									{/if}
								</h7>
								{#if $pendingApprovalsInterface.checked_pendingTransactionApprovals.length}
									<span class="fs80 lh-1 text-neutral">Selected: {$pendingApprovalsInterface.checked_pendingTransactionApprovals.length}</span>
								{/if}
							</div>
							{#if $pendingApprovalsInterface.checked_pendingTransactionApprovals.length}
								<div class="flex items-center gap-1">
									<Button text="Approve" kind="primary" size="sm" onClick={() => core.approveBulkInit()} />
									<Button text="Reject" kind="default wire" size="sm" onClick={() => core.approveBulk(false)} />
								</div>
							{/if}
						</div>

						<Search bind:value={searchString} placeholder="Search transactions..." size="sm" className="w-full!" />

						{#if Object.keys($pendingApprovalsInterface.filters).length > 0}
							<div class="grid w-full! grid-cols-2 gap-2">
								{#each Object.keys($pendingApprovalsInterface.filters) as filterId}
									{@const filterLabel = $pendingApprovalsInterface.headers.transactions.find((h) => h.id === filterId)?.text ?? filterId}
									<Dropdown
										label={filterLabel}
										labelClass="fs80 mb-1"
										size="sm"
										className="t-5"
										elementClass="fs90"
										dropdownMinWidth={250}
										items={$pendingApprovalsInterface.filters[filterId]}
										bind:selectedValue={$pendingApprovalsInterface.selectedFilters[filterId]}
										on:select={applyFilters}
									/>
								{/each}
							</div>
						{/if}
					</div>

					{#if filteredItems.length > 0}
						<div class="mt-2 flex w-full! flex-col gap-2">
							{#each filteredItems as item}
								<button class="approvalCard bg-frame b-1 b-r flex w-full! flex-row items-start gap-3 p-3 text-left" class:selected={item._checked} on:click={() => toggleItemCheck(item)}>
									<Checkbox checked={item._checked} size="sm" className="mt-1" />
									<div class="flex w-full! flex-col gap-2">
										<div class="flex w-full! items-start justify-between gap-2">
											<div class="flex flex-col gap-0.5">
												<span class="fs90 t-6 flex items-center gap-1">
													{#if item.coldWallet}
														<SvgIcon icon="outline/key" className="text-danger" size={12} />
													{/if}
													TX #{item.transactionID}
												</span>
												<span class="fs80 text-neutral">{FormatString.DateWithTime(item.createDate)}</span>
												<span class="fs80 text-neutral">Customer: {item.customer ? `${item.customer}` : ''}</span>
											</div>
											<div class="flex flex-col items-end gap-0.5">
												{#if item.amountCoin < 0}
													<span class="fs90 t-6">DUST</span>
												{:else}
													<span class="fs95 t-6 nowrap">{FormatString.Currency(item.amountCoin, { currency: item.coinCode, forceCrypto: true })}</span>
													<span class="fs80 text-neutral">≈{FormatString.Currency(item.amountFiat)}</span>
												{/if}
											</div>
										</div>

										<div class="flex w-full! flex-col gap-0.5">
											<div class="flex items-start gap-2">
												<span class="fs80 text-neutral" style="min-width: 32px;">From</span>
												<span class="fs85 t-5 break-all">{item.source ?? '--'}</span>
											</div>
											<div class="flex items-start gap-2">
												<span class="fs80 text-neutral" style="min-width: 32px;">To</span>
												<span class="fs85 t-5 break-all">{item.destination ?? '--'}</span>
											</div>
										</div>

										<div class="flex w-full! items-center justify-between gap-2 pt-1">
											<Button
												text="Details"
												kind="default light"
												size="sm"
												icon="outline/square-rounded-arrow-right"
												iconSize={12}
												onClick={() => transactionDetailsInit(item.transactionID, { approval: item })}
											/>
											<div class="flex items-center gap-1">
												<Button text="Approve" kind="primary light" size="sm" onClick={() => core.approve(true, item)} />
												<Button text="Reject" kind="default wire" size="sm" onClick={() => core.approve(false, item)} />
											</div>
										</div>
									</div>
								</button>
							{/each}
						</div>
					{:else}
						<div class="bg-frame b-r flex w-full! flex-col items-center justify-center gap-2 p-6">
							<span class="fs90 text-neutral">No transactions match your filters</span>
						</div>
					{/if}
				</div>
			{/if}
		{:else}
			<div class="shadow_s b-r fs90 flex flex-col items-center justify-center gap-1 bg-white p-3 text-center">
				<span class=" t-6">No pending approvals</span>
			</div>
		{/if}
	{/key}
{:else}
	<ActivityLoader />
{/if}

<style>
	.approvalCard {
		transition:
			border-color 0.2s ease,
			background-color 0.2s ease;
	}

	.approvalCard.selected {
		border-color: var(--bba-primary);
	}
</style>
