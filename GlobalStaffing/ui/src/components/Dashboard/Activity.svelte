<script lang="ts">
	import { sessionSettings, balanceChange } from '../../services/utilities/stores'
	import { Progress, Button } from '../../services/elements'
	import Data from '../../services/utilities/data';
	import fetch from '../../services/utilities/fetch';
	import {FormatString} from '../../services/utilities/format';
	import {hover} from '../../services/utilities/general';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';

	$: settings = $sessionSettings;
    $: newBalance = $balanceChange;
	
	let transactions;
    let recent = [];
    let pending = [];
	let data = new Data();
    let parsedData = false;
    let transactionsExist = false;

	const getTransactions = async () => {
		//settings = await data.get("sessionSettings");
		const request = await fetch.POSTJSONSILENT("GetTransactions", {recentOnly:true});
        if (request.ok) {
            transactions = await request.json();
            recent = [];
            pending = [];
            transactionsExist = false;
            parsedData = false;
            for (let transaction of transactions) {
                if (transaction.processState === 0 || transaction.processState === 1) {
                    pending.push(transaction);
                } else {
                    recent.push(transaction);
                }
            }
            transactionsExist = transactions.length > 0 ? true : false;
            parsedData = true;
        }
	}
	
	getTransactions();

    $: if (newBalance) {
        getTransactions();
    }
    
    let details = false;
    let showMoreTransactions = false;
    const openTransactions = async () => {
        let menus = await data.get("bbMenus");
        if (menus && menus["Transaction"]) {
            location.replace(menus["Transaction"])
        }
        
    }
    
    const cancelTransaction = async (id) => {
        const request = await fetch.POSTJSONSILENT("SaveTransaction", {ID: id, Cancel:true});
        if (request.ok) {
            getTransactions()
        }
    }

</script>

<div class="mb-4">
    {#if parsedData}
        {#if transactionsExist}
            {#if pending.length > 0}
                <span class="t-6 mb-2 dt w100">Pending Transactions</span>
                <div class="d-flex flex-column gap-2 mb-4">
                    {#each pending as p}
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
                                <span class="fs90 t-6 ms-auto flex-1">{FormatString.Currency(p.toAmountFiat)}</span>
                                
                            </div>
    
                            <Progress className="trans_p_prog" progress={
                                p.processStateText.toLowerCase() == "cancelling" ? 75 : 25 ||
                                p.processStateText.toLowerCase() == "Waiting Admin Confirmation" ? 50 : 25
                            }/>
    
                            <div class="d-flex justify-content-between align-items-center transactionExtras">
                                <span class="fs90 text-muted">Status: <span class="t-6">{p.processStateText}</span></span>
                                {#if p.allowCancel}
                                    <Button icon="close" text="Cancel" kind="danger round" size="xs" onClick={()=>cancelTransaction(p.ID)} />
                                {/if}
                            </div>
    
                        </div>
                    {/each}
                    {#if recent.length == 0}
                    <Button text="See All Transactions" kind="default round" onClick={openTransactions} />
                    {/if}
                </div>
            {/if}
    
            {#if recent.length > 0}
                <span class="t-6 mb-2 dt w100">Recent Transactions</span>
                <div class="d-flex flex-column gap-2 mb-4">
                    {#each recent as p,i}
                        <div class="{i > 4 && !showMoreTransactions ? "d-none" : "d-flex"} br-100 bg-default px-4 py-2 flex-column ">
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
                                <span class="fs90 t-6 ms-auto flex-1">{FormatString.Currency(p.toAmountFiat)}</span>
                                
                            </div>
                        </div>
                    {/each}
                    {#if recent.length > 4}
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
</div>

<style>

    .trans_p {transition:border-radius 0.2s ease, padding 0.2s ease;}
    :global(.trans_p.hover) {border-radius: 10px !important; padding:15px !important;}
    .transactionExtras {visibility:hidden; position:relative; height:0px; overflow:hidden; transition:height 0.3s ease;} 
    :global(.trans_p.hover .transactionExtras) {visibility:visible; height:32px; margin-top:5px;}

    :global(.trans_p_prog) { margin-top: 2px;top: 2px;}
    :global(.details .trans_p_prog) {margin-top:5px;}

</style>