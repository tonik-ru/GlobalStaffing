<script lang="ts">
    import type { PageData } from './$types';
    import { onMount, onDestroy } from 'svelte';
    import { PaymentsInterface, Payments, PaymentsIntefraceClear } from '$lib/components/Payments3/services';
    import TransactionSuccessMessage from '$lib/components/Payments3/Components/TransactionSuccessMessage.svelte';
    import SvgIcon from '$elements/SvgIcon.svelte';
    import Button from '$elements/Button.svelte';
    import { Approvals } from '$components/Header/services';
    import { Transactions } from '$components/Dashboard/services';
    import { getAccounts } from '$components/Dashboard/services';
    import { getSessionSettings } from '$lib/main-shared';
    import { goto } from '$app/navigation';
    import Storage from '$services/utilities/storage';
    import { storeUpdate } from '$services/utilities/stores';

    export let data: PageData;
    
    let isMounted = false;
    let payments = new Payments();
    const storage = new Storage();
    onMount(async () => {
        const paymentsInterface = storage.get('$PaymentsInterface');
        if (paymentsInterface) {
            await storeUpdate(PaymentsInterface, JSON.parse(paymentsInterface), {replace: true});
        }
        isMounted = true;
        console.log('$PaymentsInterface',$PaymentsInterface );
        const approvals = new Approvals();
        const _Transactions = new Transactions();
        // await _Transactions.dashboardRecentTransactions({ clearCache: true });
        const _accounts = await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
        await getSessionSettings({ notifications: true });
        setTimeout(async () => {
            await approvals.getApprovals(true);
        }, 300);
    });

    onDestroy(async () => {
        await PaymentsIntefraceClear();
    });
</script>


<div class="d-flex flex-column flex-md-row gap-3 w100">
    <div id="payWrapSlot" class="d-flex flex-column gap-3 w100 bg-frame p-4 b-r ss mx-auto">  
        <TransactionSuccessMessage />
        <div class="d-flex flex-row gap-2 ai-c jc-c">
            <Button text="New Payment" icon="arrow-left" iconSize={12} iconAlign="left" iconClass="me-4"  kind="primary round" size="xl" className="btn-w3" onClick={() => goto('/payments')} />
        </div>
    </div>
</div>

<style>
    #payWrapSlot {max-width: 650px;}
</style>