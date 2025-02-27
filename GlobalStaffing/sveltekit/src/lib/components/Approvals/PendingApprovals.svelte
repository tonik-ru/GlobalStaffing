<script lang="ts">
	import { onMount, onDestroy } from "svelte";
	import { pendingApprovalsInterface, PendingApprovals, itemsOrder } from "./services";
    import { FormatString } from "$services/utilities/format";
    import { device } from "$services/utilities/general";
    import { transactionDetailsInit } from "$components/Transactions/services";

    import ActivityLoader from "$components/loaders/ActivityLoader.svelte";
    import VirtualList2 from "$elements/VirtualList2.svelte";
    import VirtualList from "$elements/VirtualList.svelte";
    import SvgIcon from "$elements/SvgIcon.svelte";
    import Grid from "$elements/DataGrid/Grid.svelte";
	import Context from "$elements/Context.svelte";
    import Search from "$elements/Search.svelte";
    import Checkbox from "$elements/Checkbox.svelte";
    import GridVirtual from "$elements/DataGrid/GridVirtual.svelte";
    import GridVirtualCell from "$elements/DataGrid/GridVirtualCell.svelte";
    import MPCBulkSigningLoader from "$components/MPC/MPCBulkSigningLoader.svelte";
    import Button from "$elements/Button.svelte";

    const core = new PendingApprovals();
    let isMounted = false;

	let items: any[] = [];
	onMount(async () => {
		await core.init();
        items = $pendingApprovalsInterface.pendingTransactionApprovals;
        isMounted = true;
	});

	onDestroy(() => {
	
	});

    $: {
		$pendingApprovalsInterface.checked_pendingTransactionApprovals = items?.filter((i: any) => i._checked) ?? [];
	}

</script>

{#if isMounted}
    {#if $pendingApprovalsInterface.pendingTransactionApprovals.length}
        <div class="titleBar d-flex flex-row jc-between ai-c gap-2 px-4 py-2">
            <div class="d-flex flex-column p-r">
                <h7 class="m0 p0 d-flex flex-row jc-sb ai-c gap-2">
                    <span>
                        Transactions
                        <!-- {#if $device.desktop}
                            Pending Transaction Approvals
                        {:else}
                            Transactions
                        {/if} -->
                    </span>
                    {#if $pendingApprovalsInterface.pendingTransactionApprovals.length}
                        <span class="notificationDot">
                            {$pendingApprovalsInterface.pendingTransactionApprovals.length}
                        </span>
                    {/if}
                </h7>
                {#if $pendingApprovalsInterface.checked_pendingTransactionApprovals.length}
                    <span class="fs80 lh-1 p-a" style="bottom:-11px; left:0;">Selected: {$pendingApprovalsInterface.checked_pendingTransactionApprovals.length}</span>
                {/if}
            </div>
            <div class="d-flex flex-row ai-c gap-2">
                {#if $pendingApprovalsInterface.checked_pendingTransactionApprovals.length}
						<div class="d-flex ai-c jc-c ms-auto gap-1">
							<!-- <Context kind="primary light" icon="edit-full" iconSize={14} itemsIconSize={14} round={false} size="xs" className="" items={[{text:'Approve',onClick:()=>core.approveBulkInit()},{text:'Reject',onClick:()=>core.approveBulk(false)}]}
								><div slot="customButton" class="t-6 d-flex ai-c jc-c gap-1"><SvgIcon icon="bars" size={11} /><span class="fs90 lh-1">Bulk Actions</span></div></Context
							> -->
                                <Button text="Approve" kind="primary light" size="xs" className="" onClick={()=>core.approveBulkInit()} />
                                <Button text="Reject" kind="default wire" size="xs" className="" onClick={()=>core.approveBulk(false)} />
						</div>
					{/if}
                {#if $pendingApprovalsInterface.pendingTransactionApprovals.length > 3}
                    <Search size="sm" items={$pendingApprovalsInterface.pendingTransactionApprovals} on:clear={()=>{items = $pendingApprovalsInterface.pendingTransactionApprovals}} on:filtered={(e)=>{items = e.detail.items}} />
                {/if}
            </div>
        </div>

        <GridVirtual bind:items={items} bind:itemsOrder={$itemsOrder} enableReordering={false} checkedKey="_checked" headerItems={$pendingApprovalsInterface.headers.transactions}  itemRowClassName="fs90">
            <svelte:fragment slot="cell" let:header let:item>
                {#if header.id === 'id'}
                    <div class="d-flex flex-row ai-c gap-1 text-truncate">
                        {#if item.coldWallet}
                            <SvgIcon icon="outline/key" className="text-danger" data-tippy="Requires MPC Key" size={10} />
                        {/if}
                        <span >
                        {item._accountDisplayName ?? item.accountName}
                        </span>
                    </div>
                {:else if header.id === 'createDate'}
                    <span class="text-muted fs90 nowrap">
                        {FormatString.DateWithTime(item.createDate)}
                    </span>
                {:else if header.id === 'transactionID'}
                    <div class="fs80 text-primary text-decoration-underline" on:click={()=>{transactionDetailsInit(item.transactionID)}} on:keyup={(e)=>{if(e.key === 'Enter') {transactionDetailsInit(item.transactionID)}}} role="button" tabindex="0">
                        {item.transactionID}
                    </div>
                {:else if header.id === 'amountFiat'}
                    <span class="t-6 nowrap">
                        {#if item.amountCoin < 0}
                        DUST
                        {:else}
                        {FormatString.Currency(item.amountCoin, {currency: item.coinCode,forceCrypto:true})} <span class="t-4 text-muted fs90">(~{FormatString.Currency(item.amountFiat)})</span>
                        {/if}
                    </span>
                    {:else}
                    <GridVirtualCell {item} {header} />
                {/if}
            </svelte:fragment>
            <svelte:fragment slot="actions" let:item>
                    {#if item.thirdParty && item.coldWallet}
                        <SvgIcon icon="warning-black" className="svg-warning" data-tippy="MPC signature of this transaction is possible only from {item.customer} customer account." size={14} />
                    {/if}
                    <Context sizeX={30} sizeY={20} round={false} items={[
                        {text:'Approve',onClick:()=>core.approve(true, item)},
                        {text:'Reject',onClick:()=>core.approve(false, item)},
                    ]}/>
            </svelte:fragment>
        </GridVirtual>

    {:else}
        <div class="d-flex flex-column gap-1 bg-white shadow_s b-r p-3 ai-c jc-c text-center fs90">
            <span class=" t-6">No pending approvals</span>
        </div>
    {/if}
{:else}
    <ActivityLoader />
{/if}



<style>
    .grid-container {
		position: sticky;
		overflow: hidden;
		overflow-x: auto;
		min-width: 0;
		height: -webkit-fill-available !important;
		height: 100%;
		border-right: 1px solid var(--border-color);
		border-bottom: 1px solid var(--border-color);
		margin-bottom: 0;
	}
	.grid-header {
		display: flex;
		position: sticky;
		top: 0;
		background: var(--bg-frame);
		z-index: 2;
		min-width: 100%;
		border-bottom: 1px solid var(--border-color);
		border-top: 1px solid var(--border-color);
		width: fit-content;
		font-size: 0.7rem;
		font-weight: 600;
		color: #656f7d;
		height: 34px;
	}
	.grid-header .grid-cell {
		background: var(--bg-frame);
		min-width: 100px;
	}

    .grid-header .grid-cell > div {
		padding: 2px 4px;
		font-size: 0.72rem;
	}

    .grid-row {
		display: flex;
		min-width: 100%;
		width: fit-content;
		border-bottom: 1px solid var(--border-color);
	}
	.grid-row:last-of-type {
		border-bottom-right-radius: 8px;
		border-bottom-left-radius: 8px;
	}
</style>







