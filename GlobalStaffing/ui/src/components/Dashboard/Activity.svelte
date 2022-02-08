<script lang="ts">
	import { balanceChange } from '../../services/utilities/stores'
	import { Progress, Button, SvgIcon } from '../../services/elements'
	import Data from '../../services/utilities/data';
	import {FormatString} from '../../services/utilities/format';
	import {hover} from '../../services/utilities/general';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
    import {Transactions, AccountsInterface} from './services'
    import GasStation from './GasStation.svelte';

    const core = new Transactions;
	let data = new Data();

	core.dashboardRecentTransactions(); 

    $: if ($balanceChange) {
        core.dashboardRecentTransactions();
    }

    let showMoreTransactions = false;
    const openTransactions = async () => {
        let menus = await data.get("bbMenus");
        if (menus && menus["Transaction"]) {
            location.replace(menus["Transaction"])
        }
        
    }


</script>

<div id="rcTr" class="mb-4">
    {#if $AccountsInterface.objects.transactions.processed}
        {#if $AccountsInterface.objects.transactions.transactionsExist}
            <!-- PENDING TRANSACTIONS -->
            {#if $AccountsInterface.objects.transactions.pending.length > 0}
                <span class="t-6 mb-2 dt w100">Pending Transactions</span>
                <div class="d-flex flex-column gap-2 mb-4">
                    {#each $AccountsInterface.objects.transactions.pending as p}
                        <div class="trans_p d-flex br-100 bg-default px-4 py-2 flex-column " use:hover >
                            <div class="d-flex flex-row w100 align-items-center justify-content-lg-between">
    
                                <div class="d-flex flex-column w100">
                                    <div class="lh-1 mb-1">
                                        <span class="text-muted fs80 lh-1">{FormatString.Date(p.createDate)}</span>
                                        <span class="text-muted fs80 lh-1"> | {p.Account.name}</span>
                                    </div>
                                    <span class="fs90 t-4 lh-1">
                                        {p.name}
                                        {#if p.description}
                                            {p.description}
                                        {/if}
                                    </span>
                                </div>
                                <span
                                    class="fs90 t-6 ms-auto flex-1"
                                    data-tip={p.confirmStatus == 3 || (p.lastError && p.confirmStatus != 2) ? p.confirmStatus == 3 && !p.lastError ? "Cancelled" : p.lastError ? p.lastError : "Error Occurred" : undefined}
                                    class:c-p={p.confirmStatus == 3 || p.lastError}
                                    >
                                    <span class="d-flex gap-1 align-items-center">
                                        <span>
                                            {p.outgoing ? "-" : ""}{FormatString.Currency(p.toAmountFiat)}
                                        </span>
                                        {#if p.lastError && p.confirmStatus != 2 }
                                            <SvgIcon icon="warning-red" size="xxxs" />
                                            <!-- if transaction cancelled-->
                                        {:else if p.confirmStatus == 3}
                                            <SvgIcon icon="warning-black" className="text-warning" size="xxxs" />
                                        {/if}
                                    </span>
                                </span>
                                
                            </div>
    
                            <Progress className="trans_p_prog" progress={
                                p.processStateText.toLowerCase() == "cancelling" ? 75 : 25 ||
                                p.processStateText.toLowerCase() == "Waiting Admin Confirmation" ? 50 : 25
                            }/>
    
                            <div class="d-flex justify-content-between align-items-center transactionExtras">
                                <span class="fs90 text-muted">Status: <span class="t-6">{p.processStateText}</span></span>
                                <div class="d-flex flex-row gap-1">
                                    {#if p.allowCancel}
                                        <Button text="Cancel" kind="danger round" size="xs" onClick={()=>core.cancelTransaction(p.ID)} />
                                    {/if}
                                    {#if p.allowExpedite}
                                        <Button text="Expedite" data-tip="Push this transaction through immediately (higer rates might apply)" kind="primary round" size="xs" onClick={()=>core.expediteTransaction(p.ID)} />
                                    {/if}
                                </div>
                            </div>
    
                        </div>
                    {/each}
                    {#if $AccountsInterface.objects.transactions.recent.length == 0}
                    <Button text="See All Transactions" kind="default round" onClick={openTransactions} />
                    {/if}
                </div>
            {/if}
    
            <!-- RECENT TRANSACTIONS -->
            {#if $AccountsInterface.objects.transactions.recent.length > 0}
                <span class="t-6 mb-2 dt w100">Recent Activity</span>
                <div class="d-flex flex-column gap-2 mb-4">
                    {#each $AccountsInterface.objects.transactions.recent as p,i}
                        <div class="{i > 4 && !showMoreTransactions ? "d-none" : "d-flex"} br-100 bg-default px-4 py-2 flex-column ">
                            <div class="d-flex flex-row w100 align-items-center justify-content-lg-between">
    
                                <div class="d-flex flex-column w100">
                                    <div class="lh-1 mb-1">
                                        <span class="text-muted fs80 lh-1">{FormatString.Date(p.createDate)}</span>
                                        <span class="text-muted fs80 lh-1"> | {p.Account.name}</span>
                                        {#if p.confirmStatus == 3}
                                            <span class="text-muted fs80 lh-1"> | Cancelled</span>
                                        {/if}

                                    </div>
                                    <span class="fs90 t-4 lh-1">
                                        {p.name}
                                        {#if p.description}
                                            {p.description}
                                        {/if}
                                    </span>
                                </div>
                                <span class="fs90 t-6 ms-auto flex-1 text-end"
                                    data-tip={p.confirmStatus == 3 || (p.lastError && p.confirmStatus != 2) ? p.confirmStatus == 3 && !p.lastError ? "Cancelled" : p.lastError ? p.lastError : "Error Occurred" : undefined}
                                    class:c-p={p.confirmStatus == 3 || p.lastError}
                                    >
                                    
                                    <span class="d-flex gap-1 align-items-center">
                                        <span>
                                            {p.outgoing ? "-" : ""}{FormatString.Currency(p.toAmountFiat)}
                                        </span>
                                        {#if p.lastError && p.confirmStatus != 2 }
                                            <!-- if transaction cancelled-->
                                            <SvgIcon icon="warning-red" size="xxxs" />
                                        {:else if p.confirmStatus == 3}
                                            <SvgIcon icon="warning-black" className="text-warning" size="xxxs" />
                                        {/if}
                                    </span>
                                </span>
                                
                            </div>
                        </div>
                    {/each}
                    {#if $AccountsInterface.objects.transactions.recent.length > 4}
                        {#if !showMoreTransactions}
                            <Button text="Show More" kind="default round" onClick={()=>showMoreTransactions = true} />
                        {:else}
                            <Button text="See All Transactions" kind="default round" onClick={openTransactions} />
                        {/if}
                    {/if}
                </div>
            {/if}
        {:else}
            <span class="t-6 mb-2 dt w100">Recent Transactions</span>
            <span class="bg-white shadow_s br-100 db w100 p5 text-center fs-90 my-2">No Recent Transactions</span>
            <Button text="See All Transactions" kind="default round" className="w100" onClick={openTransactions} />
        {/if}
    {:else}
        <ActivityLoader/>
    {/if}
    
    <GasStation />

</div>

<style>

    .trans_p {transition:border-radius 0.2s ease, padding 0.2s ease;}
    :global(.trans_p.hover) {border-radius: 10px !important; padding:15px !important;}
    .transactionExtras {visibility:hidden; position:relative; height:0px; overflow:hidden; transition:height 0.3s ease;} 
    :global(.trans_p.hover .transactionExtras) {visibility:visible; height:32px; margin-top:5px;}

    :global(.trans_p_prog) { margin-top: 2px;top: 2px;}
    :global(.details .trans_p_prog) {margin-top:5px;}

</style>