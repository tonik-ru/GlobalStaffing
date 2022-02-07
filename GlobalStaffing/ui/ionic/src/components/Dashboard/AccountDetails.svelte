<script lang="ts">
    import { createEventDispatcher } from 'svelte'; 
    import {Transactions, accountActivity} from '../../../../src/components/Dashboard/services';
    import QR from '../../../../src/components/Invoices/QR.svelte';
    import PageEmpty from '../../../../src/components/modals/PageEmpty.svelte';
    import {Button, DataGrid, Device, Image, Label, Progress, SvgIcon, WalletAddress} from '../../../../src/services/elements';
    import {device, src} from '../../../../src/services/utilities/general';
    import {FormatString} from '../../../../src/services/utilities/format';
    import NFTType from './NFTType.svelte';

    export let open = false;
    export let data = undefined;

    const core = new Transactions;
    const dispatch = createEventDispatcher();

    let coins = [];
    let networks = [];
    if (data && data.coins) {
        for (let dc of data.coins) {
            coins.push(dc.coinCode);
            networks.push(dc.network);
        }
    }

    console.log(data)

    let promise = Promise.resolve(undefined);
    const activity = async (walletAddress) => {
        let a = await core.accountDetailsGetTransactions(walletAddress);
        return await a;
    }
    promise = activity(data.address)

    let showingMore = false;

    const showDetails = node => {
        // prevent toggle of row on some contents click cases
        if ( node.target && node.target.nodeName == "BUTTON" || node.target.closest("button") || node.target.classList.contains("gsContextMenu") || node.target.closest(".gsContextMenu")) return;
        
        let row = node.currentTarget;
        if (!row) return;

        if (row.classList.contains("active")) {
            row.classList.remove("active")
        } else {
            row.classList.add("active");
        }

    }

</script>

{#if open && data}
<svelte:component
    this={PageEmpty}
    open={open}
    data={data}
    width=1000
    kind="crystal"
    {...$$restProps}
    on:close={()=> dispatch("close")}
>
    <div slot="subtitle" class="">
        <div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
            <div class="d-flex i-vc justify-content-between gap-1 w100">
                <div class="d-flex i-vc justify-content-center justify-content-md-start gap-4 flex-column flex-md-row w100 p-4 p-md-0">
                    {#if data.typeAccount != "debitcard" && data.typeAccount != "bank" && data.typeAccount != "connector" && !data.nftStore}
                        <div class="d-flex flex-column align-items-center {$device.desktop ? "bg-white p-3 b-r ss maxW_2" : "mz8"}">
                            <QR value={data.address} size="{$device.mobile ? "80" : "150"}" title="{data.name}" text="Deposit {coins.join(", ")} only!"/>
                            <span class="fs80 text-center w90">Deposit <span class="t-6">
                            {coins.join(", ")}
                            </span> only!</span>
                        </div>
                    {/if}
                    <div class="mw100 {$device.mobile ? "d-flex flex-column align-items-center gap-1" : "gap-1"}">
                        <Device type="desktop">
                            <Label text="Account Information"/>
                        </Device>
                        <h5 class="mb-1">{data.displayName}</h5>

                        {#if !data.nftStore}
                            {#if data.typeAccount != "debitcard" && data.typeAccount != "bank" && data.typeAccount != "connector"}
                                <WalletAddress address={data.address} className="mb-2" />
                            {/if}
                            <span class="d-flex gap-2 align-items-center">
                                {#if data.typeAccount == "connector"}
                                    <span class="fs90 text-muted">{coins.join(", ")}</span>
                                {:else}
                                    {#if data.coins.length > 1}
                                        <span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted">Asset: </span>{coins.join(", ")}</span>
                                    {:else}
                                        <span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted">Asset: </span><SvgIcon coinCode={data.coins[0].coinCode} size={18} /></span>
                                    {/if}
                                {/if}
                            </span>
                            <span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted jc-c">Network:</span> {networks.join(", ")}</span>
                            <span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted jc-c">Fiat Balance:</span> <span class="t-6">{FormatString.Currency(data.balanceFiat)}</span></span>
                            {#if data.coins.length > 1}
                                <!-- <span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted jc-c">Coin Balance:</span>  <span class="t-6">{data.coins[0].balanceCoin} {data.coins[0].coinCode}</span></span> -->
                            {:else}
                                <span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted jc-c">Coin Balance:</span>  <span class="t-6">{data.coins[0].balanceCoin} {data.coins[0].coinCode}</span></span>
                            {/if}
                        {/if}
                    </div>
                </div>
            </div>
            <div class="d-flex justify-content-center flex-column gap-2 px-4 p-md-0 px-md-0">
                {#if !data.nftStore}
                    {#if data.typeAccount != "connector"}
                        <Button text="Account Activity" size="md" className="btn-md-sm" icon="graph" kind="default round btn-w1" onClick={()=>accountActivity(data)} />
                    {/if}
                    {#if data.typeAccount != "debitcard" && data.typeAccount != "bank" && data.typeAccount != "connector"}
                        {#if data.isBB}
                            <Button text="Internal Blockchain" size="md" className="btn-md-sm"  icon="cube" kind="default round btn-w1" onClick={()=> window.open(data.blockchainInternalURL,'_blank')} />
                        {/if}
                        <Button text="{data.isBB ? "External " : "View "}Blockchain" size="md" className="btn-md-sm"  kind="default round btn-w1" icon="cube" onClick={()=> window.open(data.blockchainExternalURL,'_blank')} />
                    {/if}
                    {#if data.typeAccount == "debitcard"}
                        <Button text="Fund Card" size="md" className="btn-md-sm" icon="graph" kind="default round btn-w1" onClick={()=>window["prepareFundCard"](data.id)} />
                    {/if}
                {/if}
            </div>
        </div>

        <!-- NFT COLLECTION -->
        {#if data && data.nfts && data.nfts.length > 0}
            <div class="nftCollection mt-4 p-4 p-md-0">
                <h6 class="mb-2">Assets Collection</h6>

                <DataGrid kind="minimal" flex={true} className="mb-0" componentClass="tlf">
                    <Device type="desktop,tablet">
                        <div class="grid-header">
                            <div class="grid-column w15 nowrap">Type</div>
                            <div class="grid-column flex-2">Name</div>
                            <div class="grid-column text-center">Ownership</div>
                            <div class="grid-column text-center">QTY</div>
                            <div class="grid-column text-center"></div>
                            <div class="grid-column action"></div>
                        </div>
                    </Device>
                    {#each data.nfts as nft}
                        <div class="grid-row flex-wrap" on:click={$device.desktop ? showDetails : undefined} class:c-p={$device.desktop}>
                            <div class="grid-column align-items-center"><NFTType type={nft.nftType} /></div>
                            <div class="grid-column flex-2 align-items-center">{nft.name}</div>
                            <div class="grid-column align-items-center">{nft.ownershipPercent}%</div>
                            <div class="grid-column align-items-center">{nft.assets.length}</div>
                            <div class="grid-column align-items-center">
                                <Button icon="pdf" iconSize={20} size="xs" kind="default" className="round nft_c_btn" text="Contract" onClick={() => window.open(nft.legalAgreementPDF, "_blank")} />
                            </div>
                            <div class="grid-column action justify-content-end">
                                <SvgIcon icon="arrow-down" size={14} />
                                <!-- <Context className="ms-auto" items={[
                                    {text: "Open Contract", value: "1", onClick: () => window.open(nft.legalAgreementPDF, "_blank") }
                                ]}/> -->
                            </div>

                            <div class="flex-break"></div>
                            <div class="bg-default w100 b-r-b-r b-r-b-l bt-lightgrey p-3 d-flex flex-column w100 gap-2">
                                {#each nft.assets as asset}
                                    <div class="nft_asset bg-white ss b-r d-flex flex-row gap-4 p-3 align-items-center">
                                        <Image src="{src}/content/icons/app/miner.png" />
                                        <div class="d-flex flex-column">
                                            <span class="t-6 fs100 lh-1">{asset.name}</span>
                                            <span class="fs90 lh-1 mt-1">{asset.description}</span>
                                        </div>
                                        <div class="d-flex flex-column ms-3">
                                            <Label text="Serial Number" className="mb-0" />
                                            <span class="fs100 lh-1">{asset.serialNumber}</span>
                                        </div>
                                    </div>
                                {/each}
                            </div>
                        </div>
                           

                        
                    {/each}
                </DataGrid>
        
            </div>
        {/if}


    </div>

    
    {#if !data.nftStore}
        {#await promise}
            loading
        {:then activities}
            <div class="recent">
                <div class="row g-5">
                    <div class="col col-12 col-md-8">
                        {#if activities.recent.length > 0 || activities.pending.length > 0}
                            <h6 class="mb-4">Recent Activity</h6>
                            <div class="d-flex flex-column gap-2">

                                {#if activities.pending.length > 0}
                                    <Label text="Pending Transactions" />
                                {/if}

                                {#each activities.pending as activity}
                                    <div class="trans_p d-flex b-r bg-default px-3 py-2 flex-column" >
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
                
                                        <Progress className="mt-2 mb-2" progress={
                                            activity.processStateText.toLowerCase() == "cancelling" ? 75 : 25 ||
                                            activity.processStateText.toLowerCase() == "Waiting Admin Confirmation" ? 50 : 25
                                        }/>
                
                                        <div class="d-flex justify-content-between align-items-center">
                                            <span class="fs90 text-muted">Status: <span class="t-6">{activity.processStateText}</span></span>
                                            {#if activity.allowCancel}
                                                <Button icon="close" text="Cancel" kind="danger round" size="xs" onClick={()=>core.cancelTransaction(activity.ID)} />
                                            {/if}
                                        </div>
                
                                    </div>
                                {/each}

                                {#if activities.recent.length > 0}
                                    <Label text="Recent Activity" className="mt-3"/>
                                {/if}

                                {#each activities.recent as activity, i}
                                    <div class="b-r bg-default px-3 py-2 flex-column {i>10 && !showingMore ? "dn-i" : ""}">
                                            <div class="d-flex flex-row w100 align-items-center justify-content-lg-between">
                    
                                                <div class="d-flex flex-column w100">
                                                    <div class="lh-1 mb-1">
                                                        <span class="text-muted fs80 lh-1">{FormatString.Date(activity.createDate)}</span>
                                                        {#if activity.confirmStatus == 3}
                                                            <span class="text-muted fs80 lh-1"> | Cancelled</span>
                                                        {/if}
                                                        <!-- <span class="text-muted fs80 lh-1"> | {activity.Account.name}</span> -->
                                                    </div>
                                                    <span class="fs90 t-4 lh-1">
                                                        {activity.name}
                                                        {#if activity.description}
                                                            {activity.description}
                                                        {/if}
                                                    </span>
                                                </div>
                                                <span class="fs90 t-6 ms-auto flex-1 text-end"
                                                    data-tip={activity.confirmStatus == 3 || activity.lastError ? activity.confirmStatus == 3 && !activity.lastError ? "Cancelled" : activity.lastError ? activity.lastError : "Error Occurred" : undefined}
                                                    class:c-p={activity.confirmStatus == 3 || activity.lastError}
                                                    >
                                                    
                                                    <span class="d-flex gap-1 align-items-center">
                                                        <span>
                                                            {activity.outgoing ? "-" : ""}{FormatString.Currency(activity.toAmountFiat)}
                                                        </span>
                                                        {#if activity.confirmStatus == 3 || activity.lastError}
                                                            <!-- if transaction cancelled-->
                                                            <SvgIcon icon="warning-red" size="xxxs" />
                                                        {/if}
                                                    </span>
                                                </span>

                                                
                                                
                                            </div>
                                        </div>
                                {/each}
                                    
                                {#if activities.recent.length > 10 && !showingMore}
                                    <Button text="Show More" size="md" kind="default round btn-w1 mt-2 dAlignCenter" onClick={()=> showingMore = true} />
                                {:else}
                                    <Button text="View All Transactions" size="md" icon="graph" kind="default round btn-w1 mt-2 dAlignCenter" onClick={()=>location.replace(`Transactions?w=${data.address}`)} />
                                {/if}

                            </div>
                        {:else}
                            <h6 class="mb-4">Recent Activity</h6>
                            <div class="b-r bg-default text-center p-3">
                                <span class="db text-center t-i mb-2">No Recent Activity</span>
                                <Button text="View All Transactions" size="md" className="btn-md-sm" icon="graph" kind="white round btn-w1" onClick={()=>location.replace(`Transactions?w=${data.address}`)} />
                            </div>
                        {/if}
                    </div>
                    <div class="col col-12 col-md-4">
                        <h6 class="mb-4">Recent Payments</h6>
                        <p class="text-muted">Feature Coming Soon.</p>
                        <Button text="New Payment" size="md" icon="transaction" kind="primary round btn-w1 w100" onClick={()=>location.replace("/Pay/Bill")} />
                    </div>
                </div>
            </div>
        {:catch error}
            <p style="color: red">{error.message}</p>
        {/await}
    {/if}
</svelte:component>
{/if}

<style>
    :global(.nft_c_btn svg ) {width:14px !important;}

    :global(.nft_asset img) {height:40px;}
</style>
