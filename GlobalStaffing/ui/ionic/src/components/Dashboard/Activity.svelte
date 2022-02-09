<script lang="ts">
  import {Transactions, AccountsInterface} from '../../../../src/components/Dashboard/services';
  import ActivityLoader from '../../../../src/components/loaders/ActivityLoader.svelte';
  import { Progress, Button, SvgIcon } from '../../../../src/services/elements';
  import Data from '../../../../src/services/utilities/data';
  import {FormatString} from '../../../../src/services/utilities/format';
  import {hover} from '../../../../src/services/utilities/general';
  import { balanceChange } from '../../../../src/services/utilities/stores';
  import GasStation from './GasStation.svelte';
  import PendingTransaction from './PendingTransaction.svelte'
  import RecentTransaction from './RecentTransaction.svelte'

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
                        <PendingTransaction data={p} core={core} />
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
                        <RecentTransaction className={i > 4 && !showMoreTransactions ? "d-none" : "d-flex"} data={p} core={core} />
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

    .trans_p {transition:border-radius 0.19s ease, padding 0.2s ease;}
    :global(.trans_p.hover) {border-radius: 23px !important; padding:15px !important;}
    .transactionExtras {visibility:hidden; position:relative; height:0px; overflow:hidden; transition:height 0.3s ease;} 
    :global(.trans_p.hover .transactionExtras) {visibility:visible; height:32px; margin-top:5px;}

    :global(.trans_p_prog) { margin-top: 2px;top: 2px;}
    :global(.details .trans_p_prog) {margin-top:5px;}

</style>