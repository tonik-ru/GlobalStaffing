<script lang="ts">

    import PageEmpty from '../modals/PageEmpty.svelte'
    import {SvgIcon, Label, Button, DataGrid} from '../../services/elements'
    import {FormatString} from '../../services/utilities/format'
    import { createEventDispatcher } from 'svelte'; 
    import QR from '../Invoices/QR.svelte'
    import fetch from '../../services/utilities/fetch'

    export let open = false;
    export let data = undefined;

    const dispatch = createEventDispatcher();

    let promise = Promise.resolve([]);
    const activity = async () => {
        let toDate = new Date();
        let fromDate = new Date();
        fromDate = new Date(fromDate.setDate( toDate.getDate() - 20 ));
        let activites = await fetch.POSTJSONSILENT("GetTransactions", {walletAddress:data.address, fromDate: fromDate, toDate:toDate });
        let acData = activites.json();
        if (activites.ok) {
            return acData;
        }
    }
    promise = activity();

</script>

{#if open && data}
<svelte:component
    this={PageEmpty}
    open={open}
    data={data}
    width=1000
    {...$$restProps}
    on:close={()=> dispatch("close")}
>
    <div slot="subtitle" class="mt-2 d-flex w100 flex-row gap-1">

        <div class="d-flex i-vc justify-content-between gap-1 w100">
            <div class="d-flex i-vc justify-content-center gap-4">
                <div class="d-flex flex-column align-items-center bg-white p-3 b-r ss">
                    <QR value={data.address} size="150"/>
                    <span class="fs90">Deposit <span class="t-6">{data.coinCode}</span> only!</span>
                </div>
                <div>
                    <Label text="Account Information"/>
                    <h5 class="mb-1">{data.displayName}</h5>
                    <span class="fs90 d-flex gap-2 mb-2 align-items-center t-6">{data.address} <Button kind="default" icon="clipboard" size="sm" data-tip="Copy to Clipboard" clipboard={data.address} /></span>
                    <span class="d-flex gap-2"><span class="fs90 text-muted">Asset:</span> <SvgIcon coinCode={data.coinCode} /></span>
                    <span class="d-flex gap-2 mt-1"><span class="fs90 text-muted jc-c">Network:</span> {data.network}</span>
                    <span class="d-flex gap-2"><span class="fs90 text-muted jc-c">Fiat Balance:</span> {FormatString.Currency(data.balanceFiat)}</span>
                    <span class="d-flex gap-2"><span class="fs90 text-muted jc-c">Coin Balance:</span> {data.balanceCoin} {data.coinCode}</span>
                    
                    
                </div>
            </div>
        </div>
        <div class="d-flex justify-content-start flex-column gap-2">
            <Button text="Account Transactions" size="sm" icon="transaction" kind="default round btn-w1" onClick={()=>location.replace(`Transactions?w=${data.address}`)} />
            {#if data.isBB}
                <Button text="Internal Blockchain" size="sm" icon="cube" kind="default round btn-w1" onClick={()=> window.open(data.blockchainInternalURL,'_blank')} />
            {/if}
            <Button text="{data.isBB ? "External " : "View "}Blockchain" size="sm" kind="default round btn-w1" icon="cube" onClick={()=> window.open(data.blockchainExternalURL,'_blank')} />
        </div>
    </div>
   
    {#await promise}
        loading
    {:then activities}
        <div class="recent">
            {#if activities.length > 0}
                <div class="row g-5">
                    <div class="col col-8">
                        <h6 class="mb-4">Recent Activity</h6>
                        <div class="d-flex flex-column gap-2">
                            {#each activities as activity}
                                <div class="br-100 bg-default px-4 py-2 flex-column ">
                                        <div class="d-flex flex-row w100 align-items-center justify-content-lg-between">
                
                                            <div class="d-flex flex-column w100">
                                                <div class="lh-1 mb-1">
                                                    <span class="text-muted fs80 lh-1">{FormatString.Date(activity.createDate)}</span>
                                                    <!-- <span class="text-muted fs80 lh-1"> | {activity.Account.name}</span> -->
                                                </div>
                                                <span class="fs90 t-4 lh-1">
                                                    {activity.name}
                                                    {#if activity.description}
                                                        {activity.description}
                                                    {/if}
                                                </span>
                                            </div>
                                            <span class="fs90 t-6 ms-auto flex-1">{activity.outgoing ? "-" : ""}{FormatString.Currency(activity.toAmountFiat)}</span>
                                            
                                        </div>
                                    </div>
                            {/each}
                        </div>
                    </div>
                    <div class="col col-4">
                        <h6 class="mb-4">Recent Recipients</h6>
                    </div>
                </div>
            {:else}
                <span>No Recent Transactions</span>
                <Button text="View All Transactions" />
            {/if}
        </div>
    {:catch error}
        <p style="color: red">{error.message}</p>
    {/await}
</svelte:component>
{/if}
