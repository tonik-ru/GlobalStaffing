<script lang="ts">
    import type { PageData } from './$types';
    import { onMount } from 'svelte';
    import ToggleButton from '$elements/ToggleButton.svelte';
    import { PaymentsInterface, PaymentsPageInit } from '$lib/components/Payments2/services';
	import Amount from '$components/Payments2/Amount.svelte';
    import Estimates from '$components/Payments2/Estimates.svelte';
    import RouteSettings from '$components/Payments2/Components/RouteSettings.svelte';
    import { route } from '$services/utilities/stores';
    import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import { FormatString } from '$services/utilities/format';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
    import Note from '$elements/Note.svelte';
    import Label from '$elements/Label.svelte';

    export let data: PageData;

    let isMounted = false;
    onMount(async () => {
        await PaymentsPageInit(String($route.page));
        isMounted = true;
    });

    $: feeDeductionModeText = $PaymentsInterface.ui.wizardStepsBar.transfer[$PaymentsInterface.transaction.direction - 1]?.text || '';

    $:console.log($PaymentsInterface.estimate)
</script>

<div class="d-flex flex-column gap-2 w100 ai-c my-2">
    <h6 class=" t-6 lh-sm m-0 p-0">Transfer Details</h6>
</div>

<div class="d-flex flex-column gap-2 w100">
    <Label text="Fee Deduction Mode" className="fs90 t-6 lh-sm m-0 p-0" subText={$PaymentsInterface.transaction.direction === 1 ? 'Amount Entered - Fee = Amount Received' : 'Amount Entered = Amount Received'} />
    
    <ToggleButton
        disabled={!$PaymentsInterface.ui.settings.enableModifyDirection}
        items={$PaymentsInterface.ui.wizardStepsBar.transfer}
        bind:selectedValue={$PaymentsInterface.transaction.direction}
        on:select={() => $PaymentsInterface.changeDirection(true)}
    />
</div>


{#if isMounted}
    <Amount />

    

    {#if $PaymentsInterface.estimate}

        {#if $PaymentsInterface.estimate.CoinTo?.coinCode === 'XRP' && $PaymentsInterface.estimate.CoinFrom.coinCode === 'XRP'}
            <div class="wiz_transfer_estimate_ft_nb  p0">
                <Note title="Incompatible Route" text="Currently, we don't support transfers between XRP wallets. Please choose a different coin for the source of your transfer." kind="danger" />
            </div>

        {:else}
            <div class="d-flex flex-column gap-1 w100 mt-2">
                <div class="d-flex flex-column w100">
                    <RouteSettings />
                </div>
                {#if !$PaymentsInterface.estimate._loading}
                    <div class="d-flex flex-column ">
                        <div class="d-flex flex-column w100 gap-2 mt-2 bt-1 pt-3">
                            <span class="fs90 t-6 lh-sm ">Quick Estimation</span>
                            <div id="quickEstimates" class="d-flex flex-row gap-3 w100 nowrap gap-2">
                                <div class="quickEstimatesCol d-flex flex-column">
                                    <span class="fs75 lh-1 db mb-2 t-6 text-muted">Sending</span>
                                    <span class="fs95 t-6 lh-1 db d-flex ai-c gap-1">
                                        {FormatString.Currency($PaymentsInterface.estimate.fromAmount, {forceCrypto: true, currency: $PaymentsInterface.estimate.CoinFrom?.coinCode, showCurrency:false})}
                                        <SvgIcon coinCode={$PaymentsInterface.estimate.CoinFrom?.coinCode} size={12} showCoinCode={true} />
                                    
                                    </span>

                                    {#if $PaymentsInterface.estimate.fromFeesFiat}
                                        <span class="fs75 lh-1 db mt-1">
                                            Fee: ~{FormatString.Currency($PaymentsInterface.estimate.fromFeesFiat)}
                                        </span>
                                    {/if}
                                </div>
                                <!-- <div class="separator-line"></div> -->
                                <div class="quickEstimatesCol d-flex flex-column">
                                    <span class="fs75 lh-1 db mb-2 t-6 text-muted">Receiving</span>
                                    {#if $PaymentsInterface.estimate._loading}
                                        <ContentLoader height="28"  width="50"/>
                                    {:else}
                                        <span class="fs95 t-6 lh-1 db d-flex ai-c gap-1">
                                            {FormatString.Currency($PaymentsInterface.estimate.toAmount, {forceCrypto: true, currency: $PaymentsInterface.estimate.CoinTo?.coinCode, showCurrency:false})}
                                            <SvgIcon coinCode={$PaymentsInterface.estimate.CoinTo?.coinCode} size={12} showCoinCode={true} />
                                        </span>
                                        {#if $PaymentsInterface.estimate.toFees}
                                            <span class="fs75 lh-1 db  mt-1">
                                                Fee: ~{FormatString.Currency($PaymentsInterface.estimate.toFees)}
                                            </span>
                                        {/if}
                                    {/if}
                                </div>
                            </div>
                        </div>
                    </div>
                {/if}
            </div>
        {/if}

    {:else}
        <div class="d-flex flex-column w100" style="height: 50px;">
           
        </div>
    {/if}
{:else}
    <ActivityLoader height="170" />
{/if}
<!-- <Estimates /> -->

<style>
    .separator-line {
        width: 2px;
        height: 100%;
        background:linear-gradient(to bottom, #ffffff00, #b6b6b65d, rgba(224, 224, 224, 0));
        margin: 0 2px;
    }

    .quickEstimatesCol {min-width: 80px;}
</style>