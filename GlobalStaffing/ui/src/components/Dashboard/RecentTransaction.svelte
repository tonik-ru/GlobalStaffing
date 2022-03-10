<script lang="ts">
    import {hover} from '../../services/utilities/general';
    import {FormatString} from '../../services/utilities/format';
    import {SvgIcon, Button, ModalHandler } from '../../services/elements';

    export let data = undefined;
    export let core = undefined;
    export let className = "";
    export let expand = false;
    // const core = new Transactions;

    let modalOpen = false;

</script>

{#if data}
    <div class="trans_rec br-100 bg-default px-4 py-2 flex-column {className}" class:hover={expand} use:hover={expand}>
        <div class="d-flex flex-row w100 align-items-center justify-content-lg-between">

            <div class="d-flex flex-column w100">
                <div class="lh-1 mb-1">
                    <span class="text-muted fs80 lh-1">{FormatString.Date(data.createDate)}</span>
                    <span class="text-muted fs80 lh-1"> | {data.outgoing ? (data.type == 9 ? "Transfer from:" : "From:") + " " : "To: "} <span class="t-4 text-color">{data.Account.name}</span></span>
                    {#if data.confirmStatus == 3}
                        <span class="text-muted fs80 lh-1"> | Cancelled</span>
                    {/if}

                </div>
                <span class="fs90 t-4 lh-1">
                    {data.type == 9 ? data.name+":" : data.name}
                    {#if data.description}
                        {data.description}
                    {/if}
                </span>
            </div>
            <span class="fs90 t-6 ms-auto flex-1 text-end"
                data-tip={data.confirmStatus == 3 || (data.lastError && data.confirmStatus != 2) ? data.confirmStatus == 3 && !data.lastError ? "Cancelled" : data.lastError ? data.lastError : "Error Occurred" : undefined}
                class:c-p={data.confirmStatus == 3 || data.lastError}
                >
                
                <span class="d-flex gap-1 align-items-center">
                    <span>
                        {data.outgoing ? "-" : ""}{FormatString.Currency(data.toAmountFiat)}
                    </span>
                    {#if data.lastError && data.confirmStatus != 2 }
                        <!-- if transaction cancelled-->
                        <SvgIcon icon="warning-red" size="xxxs" />
                    {:else if data.confirmStatus == 3}
                        <SvgIcon icon="warning-black" className="text-warning" size="xxxs" />
                    {/if}
                </span>
            </span>

        </div>

        {#if data.externalPrivateInvoiceID || (data.lastError && data.confirmStatus != 2)}
            <div class="d-flex justify-content-between align-items-center transactionExtras">

                <!-- <div class="d-flex flex-column">
                    <span class="fs80 text-muted">From Wallet: <WalletAddress shorten address={data.fromAddress}/> </span>
                    <span class="fs80 text-muted">To Wallet: <WalletAddress shorten address={data.toAddress}/> </span>
                </div> -->

                <div class="d-flex flex-row gap-1">
                    {#if data.externalPrivateInvoiceID}
                        <Button text="Receipt" kind="primary round" size="xs" onClick={()=>core.getReceipt(data.externalPrivateInvoiceID)} />
                    {/if}
                    {#if data.lastError && data.confirmStatus != 2 }
                        <Button kind="default round" size="xs" text="Help" icon="helpdesk" onClick={()=>modalOpen = true}/>
                    {/if}
                </div>
            </div>
        {/if}
    </div>
{/if}

{#if modalOpen && data}
    <ModalHandler type="helpdesk" taskID={2} bind:open={modalOpen} addonData={{transactionID:data.ID, lastError: data.lastError}} />
{/if}

<style>

    .trans_rec {transition: padding 0.1s ease;}
    :global(.trans_rec.hover) {border-radius: 23px !important; padding:15px !important; }
    .transactionExtras {visibility:hidden; position:relative; height:0px; overflow:hidden; transition:height 0.15s ease;} 
    :global(.trans_rec.hover .transactionExtras) {visibility:visible; height:40px; margin-top:5px;}

    :global(.trans_p_prog) { margin-top: 2px;top: 2px;}
    :global(.details .trans_p_prog) {margin-top:5px;}

</style>