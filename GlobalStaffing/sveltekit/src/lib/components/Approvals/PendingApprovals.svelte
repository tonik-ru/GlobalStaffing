<script lang="ts">
	import { onMount, onDestroy } from "svelte";
	import { pendingApprovalsInterface, PendingApprovals } from "./services";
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

    const core = new PendingApprovals();
    let isMounted = false;
    let gridContainer: HTMLDivElement;
    let vl;
    let shiftIsHeld = false;
    let lastClickedCheckbox: number | undefined = undefined;

	onMount(async () => {
		await core.init();
        isMounted = true;
        document.addEventListener('keydown', handleKeyDown);
		document.addEventListener('keyup', handleKeyUp);
	});

	onDestroy(() => {
		document.removeEventListener('keydown', handleKeyDown);
		document.removeEventListener('keyup', handleKeyUp);
	});

    const handleKeyDown = (e: KeyboardEvent) => {
		if (e.key === 'Shift') shiftIsHeld = true;
	};

	const handleKeyUp = (e: KeyboardEvent) => {
		if (e.key === 'Shift') shiftIsHeld = false;
	};

    const handleCheckboxClick = (index: number, checked: boolean) => {
		if (shiftIsHeld && lastClickedCheckbox !== undefined) {
			const start = Math.min(lastClickedCheckbox, index);
			const end = Math.max(lastClickedCheckbox, index);
			const rangeToUpdate = items.slice(start, end + 1);
			for (let item of rangeToUpdate) {
				item['_checked'] = checked;
			}
			// Force reactivity
			items = [...items];
		}
		lastClickedCheckbox = index;
	};

    let searchString = '';
    let isSearching = false;
    let items: any[] = [];
    let searchFiltered: any[] = [];

    $: {
        // First set base items from store
        const baseItems = Array.isArray($pendingApprovalsInterface.pendingTransactionApprovals) 
            ? $pendingApprovalsInterface.pendingTransactionApprovals 
            : [];
            
        // Then apply search filter if needed
        items = (searchString && !isSearching) ? searchFiltered : baseItems;
        $pendingApprovalsInterface.checked_pendingTransactionApprovals = items.filter(i=>i._checked) ?? [];
    }
    

</script>

{#if isMounted}
    {#if $pendingApprovalsInterface.pendingTransactionApprovals.length}
        <div class="titleBar d-flex flex-row jc-between ai-c gap-2 mb-2">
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
                {#if $pendingApprovalsInterface.pendingTransactionApprovals.length > 3}
                    <Search bind:searchString bind:isSearching items={$pendingApprovalsInterface.pendingTransactionApprovals} bind:filteredItems={searchFiltered} />
                {/if}
            </div>
        </div>
        <Grid
            dynamicHeaders={$pendingApprovalsInterface.headers.transactions}
            mobileFlex={false}
            tabletColumnsIndex="0,1,2,3,4,5,11"
            mobileColumnsIndex="0,1,2,11"
            allowToggle={true}
            componentClass="tlf"
          
            
            >
                <VirtualList bind:this={vl} {items} extraLoadOffset={300} itemClass="ffff" activeItemClass="ffff2" className="g-r " topElementClass="g-r" bottomElementClass="g-r" let:item let:index>
                    <div class="ffff g-r">
                        <div class="g-c fs80 text-muted">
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
                        <div class="g-c fs80 text-muted">
                            {FormatString.DateWithTime(item.createDate)}
                        </div>
                        <div class="g-c fs80 text-primary text-decoration-underline" on:click={()=>{transactionDetailsInit(item.transactionID)}} on:keyup={(e)=>{if(e.key === 'Enter') {transactionDetailsInit(item.transactionID)}}} role="button" tabindex="0">
                            {item.transactionID}
                        </div>
                        <div class="g-c fs80 text-truncate" >
                            <span class="d-flex flex-row ai-c gap-1">
                                {#if item.coldWallet}
                                    <SvgIcon icon="outline/key" data-tippy="Requires MPC Key" size={10} />
                                {/if}
                                <span data-tippy={item._accountDisplayName ?? item.accountName}>
                                    {item._accountDisplayName ?? item.accountName}
                                </span>
                            </span>
                        </div>
                        <div class="g-c fs80 text-truncate" data-tippy={item.customer}>
                            {item.customer}
                        </div>
                        <div class="g-c fs80 text-truncate" data-tippy={item.triggerBy}>
                            {item.triggerBy}
                        </div>
                        <div class="g-c fs80 text-truncate" data-tippy={item.type}>
                            {item.type}
                        </div>
                        <div class="g-c fs80 nowrap">
                            <span class="d-flex flex-row ai-c gap-1 t-6">
                                {FormatString.Currency(item.amountCoin, {currency: item.coinCode,forceCrypto:true})} <span class="t-4">(~{FormatString.Currency(item.amountFiat)})</span>
                            </span>
                        </div>
                        <div class="g-c  d-flex jc-e ai-c">
                            {#if item.thirdParty && item.coldWallet}
                                <SvgIcon icon="warning-black" className="svg-warning" data-tippy="MPC signature of this transaction is possible only from {item.customer} customer account." size={14} />
                            {/if}
                            <Context size="xs" round={false} items={[
                                {text:'Approve',onClick:()=>{}},
                                {text:'Reject',onClick:()=>{}},
                            ]}/>
                        </div>
                    </div>
                </VirtualList>
        </Grid>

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







