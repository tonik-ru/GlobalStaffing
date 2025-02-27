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

    const core = new PendingApprovals();
    let isMounted = false;

	onMount(async () => {
		await core.init();
        isMounted = true;
       
	});

	onDestroy(() => {
	
	});

    let searchString = '';
    let isSearching = false;
    let items: any[] = [];
    let searchFiltered: any[] = [];

    $: {
		$pendingApprovalsInterface.checked_pendingTransactionApprovals = $pendingApprovalsInterface?.pendingTransactionApprovals?.filter((i: any) => i._checked) ?? [];
	}

    // $: {
    //     const baseItems = Array.isArray($pendingApprovalsInterface.pendingTransactionApprovals) 
    //         ? $pendingApprovalsInterface.pendingTransactionApprovals 
    //         : [];
    //     items = (searchString && !isSearching) ? searchFiltered : baseItems;
    //     $pendingApprovalsInterface.checked_pendingTransactionApprovals = items.filter((i: any) => i._checked) ?? [];
    // }

</script>

{#if isMounted}
    {#if $pendingApprovalsInterface.pendingTransactionApprovals.length}
        <div class="titleBar d-flex flex-row jc-between ai-c gap-2 px-4 py-2">
            <div class="d-flex flex-column p-r">
                <h7 class="m0 p0 d-flex flex-row jc-sb ai-c gap-2">
                    <span>
                        {#if $device.desktop}
                            Pending Transaction Approvals
                        {:else}
                            Transactions
                        {/if}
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
						<div class="d-flex ai-c jc-c ms-auto">
							<Context kind="primary light" icon="edit-full" iconSize={14} itemsIconSize={14} round={false} size="xs" className="" items={[{text:'Approve',onClick:()=>core.approveBulkInit()},{text:'Reject',onClick:()=>core.approveBulk(false)}]}
								><div slot="customButton" class="t-6 d-flex ai-c jc-c gap-1"><SvgIcon icon="bars" size={11} /><span class="fs90 lh-1">Bulk Actions</span></div></Context
							>
						</div>
					{/if}
                {#if $pendingApprovalsInterface.pendingTransactionApprovals.length > 3}
                    <Search disabled size="sm" bind:searchString bind:isSearching items={$pendingApprovalsInterface.pendingTransactionApprovals} bind:filteredItems={searchFiltered} />
                {/if}
            </div>
        </div>

        <GridVirtual bind:items={$pendingApprovalsInterface.pendingTransactionApprovals} bind:itemsOrder={$itemsOrder} enableReordering={false} checkedKey="_checked" headerItems={$pendingApprovalsInterface.headers.transactions}  itemRowClassName="fs90">
            <svelte:fragment slot="cell" let:header let:item>
                {#if header.id === 'id'}
                    <div class="d-flex flex-row ai-c gap-1 text-truncate">
                        {#if item.coldWallet}
                            <SvgIcon icon="outline/key" data-tippy="Requires MPC Key" size={10} />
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

        <!-- <Grid
            dynamicHeaders={$pendingApprovalsInterface.headers.transactions}
            mobileFlex={false}
            tabletColumnsIndex="0,1,2,3,8,9"
            mobileColumnsIndex="0,1,2,8,9"
            allowToggle={true}
            componentClass=""
            sortable={true}
            allowHorizontalScroll={true}
            bind:items={items}
            >
                <VirtualList bind:this={vl} {items} extraLoadOffset={300} itemClass="ffff" activeItemClass="ffff2" className="g-r " topElementClass="g-r" bottomElementClass="g-r" let:item let:index>
                    <div class="ffff g-r">
                        <div class="g-c fs80 text-muted" class:pin={$pendingApprovalsInterface.headers.transactions[0].pin}>
                            <Checkbox
									size="sm"
									checked={items[index]['_checked']}
									on:change={() => {
										items[index]['_checked'] = !items[index]['_checked'];
										handleCheckboxClick(index, items[index]['_checked'] ?? false);
										// items = [...items];
									}}
								/>
                        </div>
                        <div class="g-c fs80 text-muted wrap" class:pin={$pendingApprovalsInterface.headers.transactions[1].pin}>
                            {FormatString.DateWithTime(item.createDate)}
                        </div>
                        <div class="g-c fs80 text-primary text-decoration-underline" class:pin={$pendingApprovalsInterface.headers.transactions[2].pin} on:click={()=>{transactionDetailsInit(item.transactionID)}} on:keyup={(e)=>{if(e.key === 'Enter') {transactionDetailsInit(item.transactionID)}}} role="button" tabindex="0">
                            {item.transactionID}
                        </div>
                        <div class="g-c fs80">
                            <span class="d-flex flex-row ai-c gap-1 text-truncate">
                                {#if item.coldWallet}
                                    <SvgIcon icon="outline/key" data-tippy="Requires MPC Key" size={10} />
                                {/if}
                                <span data-tippy={item._accountDisplayName ?? item.accountName}>
                                    {item._accountDisplayName ?? item.accountName}
                                </span>
                            </span>
                        </div>
                        <div class="g-c fs80 text-truncate " data-tippy={item.customer}>
                       
                                {item.customer}
                       
                        </div>
                        <div class="g-c fs80 text-truncate" data-tippy={item.triggerBy}>
                           
                                {item.triggerBy}
                           
                        </div>
                        <div class="g-c fs80 text-truncate " data-tippy={item.detail}>
                           
                                {item.detail}
                           
                        </div>
                        <div class="g-c fs80 text-truncate" >
                            <div class="d-flex flex-column lh-sm">
                                <span data-tippy={item.type}>{item.type}</span>
                                {#if item.userNote}
                                    <span class="t-4 fs90 t-i text-truncate" data-tippy={item.userNote}>
                                        {item.userNote}
                                    </span>
                                {/if}

                            </div>
                        </div>
                        <div class="g-c fs80 nowrap">
                            <span class="d-flex flex-row ai-c gap-1 t-6">
                                {#if item.amountCoin < 0}
                                    DUST
                                {:else}
                                    {FormatString.Currency(item.amountCoin, {currency: item.coinCode,forceCrypto:true})} <span class="t-4">(~{FormatString.Currency(item.amountFiat)})</span>
                                {/if}
                            </span>
                        </div>
                        <div class="g-c">
                            <div class=" d-flex jc-e ai-c">
                                {#if item.thirdParty && item.coldWallet}
                                    <SvgIcon icon="warning-black" className="svg-warning" data-tippy="MPC signature of this transaction is possible only from {item.customer} customer account." size={14} />
                                {/if}
                                <Context size="xs" round={false} items={[
                                    {text:'Approve',onClick:()=>{}},
                                    {text:'Reject',onClick:()=>{}},
                                ]}/>
                             </div>
                        </div>
                    </div>
                </VirtualList>
        </Grid> -->

    <!-- <div bind:this={gridContainer} id="bbGridMin" class="grid-container" tabindex="0" tabIndex={0} role="grid">
        <VirtualList2 items={$pendingApprovalsInterface.pendingApprovalsView ?? []} itemHeight={30} >
            <div slot="header" class="grid-header">
				{#each $pendingApprovalsInterface.gridHeaders as header}
                    <div class="grid-cell" style="width:100px;">
                        {header}
                    </div>
                {/each}
            </div>
   
            <div
                data-index={index}
                slot="item"
                let:index
                let:style
                {style}
                class="grid-row"
                role="cell"
                tabindex={0}
                >
                    <div class="d-flex flex-row">
                        <div class="d-flex flex-column">
                            <span class="t-6">{$pendingApprovalsInterface.pendingApprovalsView[index].transactionID}</span>
                        </div>
                    </div>
                </div>
        </VirtualList2>
    </div> -->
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







