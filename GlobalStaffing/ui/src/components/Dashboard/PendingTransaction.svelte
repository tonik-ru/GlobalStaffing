<script lang="ts">
    import {hover} from '../../services/utilities/general';
    import {FormatString} from '../../services/utilities/format';
    import { Progress, Button, SvgIcon, ModalHandler } from '../../services/elements';

    export let data = undefined;
    export let core = undefined;
    export let className = "";
    export let expand = false;

    let modalOpen = false;

</script>

{#if data}
    <div class="trans_p d-flex br-100 bg-default px-4 py-2 flex-column {className}" class:hover={expand} use:hover={expand} >
        <div class="d-flex flex-row w100 align-items-center justify-content-lg-between">

            <div class="d-flex flex-column w100">
                <div class="lh-1 mb-1">
                    <span class="text-muted fs80 lh-1">{FormatString.Date(data.createDate)}</span>
                    <span class="text-muted fs80 lh-1"> | {data.Account.name}</span>
                </div>
                <span class="fs90 t-4 lh-1">
                    {data.name}
                    {#if data.description}
                        {data.description}
                    {/if}
                </span>
            </div>
            <span
                class="fs90 t-6 ms-auto flex-1"
                data-tip={data.confirmStatus == 3 || (data.lastError && data.confirmStatus != 2) ? data.confirmStatus == 3 && !data.lastError ? "Cancelled" : data.lastError ? data.lastError : "Error Occurred" : undefined}
                class:c-p={data.confirmStatus == 3 || data.lastError}
                >
                <span class="d-flex gap-1 align-items-center">
                    <span>
                        {data.outgoing ? "-" : ""}{FormatString.Currency(data.toAmountFiat)}
                    </span>
                    {#if data.lastError && data.confirmStatus != 2 }
                        <SvgIcon icon="warning-red" size="xxxs" />
                        <!-- if transaction cancelled-->
                    {:else if data.confirmStatus == 3}
                        <SvgIcon icon="warning-black" className="text-warning" size="xxxs" />
                    {/if}
                </span>
            </span>
            
        </div>

        <Progress className="trans_p_prog" progress={
            data.processStateText.toLowerCase() == "cancelling" ? 75 : 25 ||
            data.processStateText.toLowerCase() == "Waiting Admin Confirmation" ? 50 : 25
        }/>

        <div class="d-flex justify-content-between align-items-center transactionExtras">
            <span class="fs90 text-muted">Status: <span class="t-6">{data.processStateText}</span></span>
            <div class="d-flex flex-row gap-1">
                {#if data.allowCancel}
                    <Button text="Cancel" kind="danger round" size="xs" onClick={()=>core.cancelTransaction(data.ID)} />
                {/if}
                {#if data.allowExpedite}
                    <Button text="Expedite" data-tip="Push this transaction through immediately (higer rates may apply)" kind="primary round" size="xs" onClick={()=>core.expediteTransaction(data.ID)} />
                {/if}
                {#if data.lastError && data.confirmStatus != 2 }
                    <Button kind="default round" size="xs" text="Help" icon="helpdesk" onClick={()=>modalOpen = true}/>
                {/if}
            </div>
        </div>

    </div>
{/if}

{#if modalOpen && data}
    <ModalHandler type="helpdesk" taskID={2} bind:open={modalOpen} addonData={{transactionID:data.ID, lastError: data.lastError}} />
{/if}

<style>

    .trans_p {transition: padding 0.1s ease;}
    :global(.trans_p.hover) {border-radius: 23px !important; padding:15px !important;}
    .transactionExtras {visibility:hidden; position:relative; height:0px; overflow:hidden; transition:height 0.15s ease;} 
    :global(.trans_p.hover .transactionExtras) {visibility:visible; height:32px; margin-top:5px;}

    :global(.trans_p_prog) { margin-top: 2px;top: 2px;}
    :global(.details .trans_p_prog) {margin-top:5px;}

</style>