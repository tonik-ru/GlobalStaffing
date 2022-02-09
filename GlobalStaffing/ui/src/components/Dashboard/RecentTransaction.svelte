<script lang="ts">
    import {hover} from '../../services/utilities/general';
    import {FormatString} from '../../services/utilities/format';
    import {SvgIcon } from '../../services/elements';

    export let data = undefined;
    export let core = undefined;
    export let className = "";
    export let expand = false;
    // const core = new Transactions;

</script>

{#if data}
    <div class="br-100 bg-default px-4 py-2 flex-column {className}">
        <div class="d-flex flex-row w100 align-items-center justify-content-lg-between">

            <div class="d-flex flex-column w100">
                <div class="lh-1 mb-1">
                    <span class="text-muted fs80 lh-1">{FormatString.Date(data.createDate)}</span>
                    <span class="text-muted fs80 lh-1"> | {data.Account.name}</span>
                    {#if data.confirmStatus == 3}
                        <span class="text-muted fs80 lh-1"> | Cancelled</span>
                    {/if}

                </div>
                <span class="fs90 t-4 lh-1">
                    {data.name}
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
    </div>
{/if}

<style>

    .trans_p {transition:border-radius 0.19s ease, padding 0.2s ease;}
    :global(.trans_p.hover) {border-radius: 23px !important; padding:15px !important;}
    .transactionExtras {visibility:hidden; position:relative; height:0px; overflow:hidden; transition:height 0.3s ease;} 
    :global(.trans_p.hover .transactionExtras) {visibility:visible; height:32px; margin-top:5px;}

    :global(.trans_p_prog) { margin-top: 2px;top: 2px;}
    :global(.details .trans_p_prog) {margin-top:5px;}

</style>