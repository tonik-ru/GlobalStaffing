<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { pendingApprovalsInterface, PendingApprovals, itemsOrder } from './services';
	import { FormatString } from '$services/utilities/format';
	import { device } from '$services/utilities/general';
	import { transactionDetailsInit } from '$components/Transactions/services';

	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import VirtualList2 from '$elements/VirtualList2.svelte';
	import VirtualList from '$elements/VirtualList.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Grid from '$elements/DataGrid/Grid.svelte';
	import Context from '$elements/Context.svelte';
	import Search from '$elements/Search.svelte';
	import Checkbox from '$elements/Checkbox.svelte';
	import GridVirtual from '$elements/DataGrid/GridVirtual.svelte';
	import GridVirtualCell from '$elements/DataGrid/GridVirtualCell.svelte';
	import MPCBulkSigningLoader from '$components/MPC/MPCBulkSigningLoader.svelte';
	import Button from '$elements/Button.svelte';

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

	$: {
		$pendingApprovalsInterface.checked_pendingTransactionApprovals = items?.filter((i: any) => i._checked) ?? [];
		if ($pendingApprovalsInterface.key && !searchString) {
			items = $pendingApprovalsInterface.pendingTransactionApprovals;
		}
	}
</script>

{#if isMounted}
	{#key $pendingApprovalsInterface.key}
		{#if $pendingApprovalsInterface.pendingTransactionApprovals.length}
			<GridVirtual
				search
				bind:items
				bind:searchString
				bind:itemsOrder={$itemsOrder}
				enableReordering={false}
				itemHeight={36}
				checkedKey="_checked"
				headerItems={$pendingApprovalsInterface.headers.transactions}
				itemRowClassName="fs85"
				toolbarClassName="px-3 py-2"
			>
				<div slot="toolbar-left" class="w-full!">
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
							{#if $pendingApprovalsInterface.checked_pendingTransactionApprovals.length}
								<span class="fs80 lh-1">Selected: {$pendingApprovalsInterface.checked_pendingTransactionApprovals.length}</span>
							{/if}
						</div>
						<div class="flex flex-row items-center gap-2">
							{#if $pendingApprovalsInterface.checked_pendingTransactionApprovals.length}
								<div class="ms-auto flex items-center justify-center gap-1">
									<!-- <Context kind="primary light" icon="edit-full" iconSize={14} itemsIconSize={14} round={false} size="xs" className="" items={[{text:'Approve',onClick:()=>core.approveBulkInit()},{text:'Reject',onClick:()=>core.approveBulk(false)}]}
									><div slot="customButton" class="t-6 flex items-center justify-center gap-1"><SvgIcon icon="bars" size={11} /><span class="fs90 lh-1">Bulk Actions</span></div></Context
								> -->
									<Button text="Approve" kind="primary" size="xs" className="" onClick={() => core.approveBulkInit()} />
									<Button text="Reject" kind="default wire" size="xs" className="" onClick={() => core.approveBulk(false)} />
								</div>
							{/if}
							<!-- <Search
							size="sm"
							items={$pendingApprovalsInterface.pendingTransactionApprovals}
							on:clear={() => {
								items = $pendingApprovalsInterface.pendingTransactionApprovals;
							}}
							on:filtered={(e) => {
								items = e.detail.items;
							}}
						/> -->
						</div>
					</div>
				</div>

				<svelte:fragment slot="cell" let:header let:item>
					{#if header.id === 'id'}
						<div class="flex flex-row items-center gap-1 truncate">
							{#if item.coldWallet}
								<SvgIcon icon="outline/key" className="text-danger" data-tippy="Requires Key: {item.accountID}-{item.accountName}" size={10} />
							{/if}
							<span>
								{item._accountDisplayName ?? item.accountName}
							</span>
						</div>
					{:else if header.id === 'createDate'}
						<span class="text-muted fs90 nowrap">
							{FormatString.DateWithTime(item.createDate)}
						</span>
					{:else if header.id === 'transactionID'}
						<div
							class="fs80 text-primary text-decoration-underline"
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
					<!-- {#if item.thirdParty && item.coldWallet}
						<SvgIcon icon="warning-black" className="svg-warning" data-tippy="MPC signature of this transaction is possible only from {item.customer} customer account." size={14} />
					{/if} -->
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
			<div class="shadow_s b-r fs90 flex flex-col items-center justify-center gap-1 bg-white p-3 text-center">
				<span class=" t-6">No pending approvals</span>
			</div>
		{/if}
	{/key}
{:else}
	<ActivityLoader />
{/if}

<style>
</style>
