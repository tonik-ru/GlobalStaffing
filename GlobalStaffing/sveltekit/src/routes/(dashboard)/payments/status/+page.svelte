<script lang="ts">
    import type { PageData } from './$types';
    import { PaymentsInterface, Payments } from '$lib/components/Payments3/services';
    import SvgIcon from '$elements/SvgIcon.svelte';

    import { onMount } from 'svelte';

    export let data: PageData;
    
    let isMounted = false;
    let payments = new Payments();

    onMount(async () => {
        // await payments.init();
        isMounted = true;
    });
</script>

<div class="d-flex flex-column flex-md-row gap-3 w100">
    <div id="payWrapSlot" class="d-flex flex-column gap-3 w100 bg-frame p-4 b-r ss mx-auto">  
        <div class="d-flex flex-column gap-3 AlignCenter">
            <SvgIcon icon="/nopack/animated-success" size={70} className="AlignCenter" />
            <h5 class="AlignCenter">Transaction Successful</h5>
        </div>

        <div class="transactionStatusCheck d-flex flex-column mx-auto gap-2">

            <div class="transactionStatusCheckItem d-flex flex-row gap-2 ai-c jc-cs t-5 ">
                <SvgIcon icon="check-circle-green" size={14} />
                <span>Transaction Initiated</span>
            </div>

            <div class="transactionStatusCheckItem d-flex flex-row gap-2 ai-c jc-cs t-5 ">
                <SvgIcon icon="nopack/animated-fixed-loader" size={14} />
                <span>Pending Admin Approval</span>
            </div>

            <div class="transactionStatusCheckItem d-flex flex-row gap-2 ai-c jc-cs t-5 ">
                <SvgIcon icon="nopack/animated-fixed-loader" size={14} />
                <span>MPC Signature</span>
            </div>

            <div class="transactionStatusCheckItem d-flex flex-row gap-2 ai-c jc-cs t-5 ">
                <SvgIcon icon="nopack/animated-fixed-loader" size={14} />
                <span>Transferring to Wallet</span>
            </div>

            <div class="transactionStatusCheckItem d-flex flex-row gap-2 ai-c jc-cs t-5 ">
                <SvgIcon icon="check-circle-green" size={14} />
                <span>Transfer Complete</span>
            </div>

        </div>

    </div>
</div>

<style>
    #payWrapSlot {max-width: 700px;}
    .transactionStatusCheck{width:200px;}
    .transactionStatusCheckItem {position: relative; font-size: 11px; line-height: 18px}
    :global(.transactionStatusCheckItem > span, .transactionStatusCheckItem > svg) {z-index: 2; position: relative;}
    .transactionStatusCheckItem::before {
        content: '';
        display: block;
        position: absolute;
        top: 16px;
        left: 6.5px;
        width: 1px;
        height: 12px;
        background-color: #89898930;
        z-index: 1;
    }
    .transactionStatusCheckItem:last-child::before {display: none;}
</style>