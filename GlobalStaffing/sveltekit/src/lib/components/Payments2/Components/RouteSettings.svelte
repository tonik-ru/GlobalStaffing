<script context="module">
    import { PaymentsInterface } from '../services';
    import { get } from 'svelte/store';
    export const convertSlippageToAmount = (slippage, amount) => {
        const $Payments = get(PaymentsInterface);
		return ($Payments.transaction._convertedSlippageToAmount = amount * (slippage / 100));
	};
</script>

<script lang="ts">
    import { eDestinationTypes, eProfileSegments, eExchangeProviderType } from '$lib/services/misc/types';
    import { FormatString } from '$lib/services/utilities/format';

    import DefiTradingWalletInfoModal from '$components/Payments2/Components/DefiTradingWalletInfoModal.svelte';
    import Dropdown from '$elements/Dropdown.svelte';
    import Slider from '$elements/Slider.svelte';
    import Input from '$elements/Input.svelte';
    import SvgIcon from '$elements/SvgIcon.svelte';
    import Tip from '$elements/Tip.svelte';
    import ToggleSwitch from '$elements/ToggleSwitch.svelte';
    import Link from '$elements/Link.svelte';
    import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
    
    export let fullMode = false;

    let defiTradingWalletInfoModal = false;
    let hscTmr;
	let hscValue;
	const handleSlippageChange = async (instant = false) => {
		if ($PaymentsInterface.transaction.allowedSlippage === hscValue) return;
		clearTimeout(hscTmr);
		hscTmr = setTimeout(
			async () => {
				await $PaymentsInterface.estimateAmountWithLoader(true);
				convertSlippageToAmount($PaymentsInterface.transaction.allowedSlippage, $PaymentsInterface.estimate?.fromAmountFiat);
				hscValue = $PaymentsInterface.transaction.allowedSlippage;
			},
			instant ? 1 : 800
		);
	};

    $: isBankWithdraw =
		($PaymentsInterface.transaction._destinationProfile?.type == eDestinationTypes.Exchange && $PaymentsInterface.transaction._destinationProfile?.segment == eProfileSegments.Bank) ||
		($PaymentsInterface.ui.settings.isSpritz && $PaymentsInterface.transaction._destinationProfile?.type == eDestinationTypes.SpritzBank);

</script>

{#if $PaymentsInterface.estimate?._loading}
    <div class="d-flex flex-column w100">
        <ActivityLoader height="120" />
    </div>
{:else if $PaymentsInterface.estimate}
    {#if !$PaymentsInterface.uiData.exchange.directRoute && $PaymentsInterface.uiData.exchange.exchangeTypes.length}
        <div class="d-flex flex-column gap-2 w100  {fullMode ? '' : ''}">
            <span class="fs90 t-6 lh-sm ">Route Settings</span>
            <div class="d-flex flex-row gap-1 w100">
                <div class="d-flex flex-column routeSettingItem" >
                    <span class="fs75 lh-1 db mb-2 t-6 text-muted">Exchange Type</span>
                    <Dropdown
                        size="sm"
                        items={$PaymentsInterface.uiData.exchange.exchangeTypes}
                        itemsConstructor="text:Value,value:ID"
                        itemSelectedKey="Selected"
                        elementClass="fs90"
                        required
                        bind:selectedValue={$PaymentsInterface.transaction.exchangeProviderType}
                        on:select={async () => {
                            await $PaymentsInterface.estimateAmountWithLoader(true, false);
                            convertSlippageToAmount;
                        }}
                    />
                </div>
                {#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi}
                    <div class="routeSettingItem d-flex flex-column ">
                        <span class="fs75 lh-1 db mb-2 t-6 text-muted">Allowed Slippage</span>
                        <Slider
                            bind:minValue={$PaymentsInterface.transaction.allowedSlippage}
                            min={0}
                            max={10}
                            inputMax={100}
                            step={0.1}
                            range={false}
                            showInputOnly
                            showInput
                            shortCuts={[0.1, 0.5, 1, 3, 5]}
                            className="mb-1"
                            inputSize="sm"
                            inputSuffixSymbol="%"
                            on:set={() => handleSlippageChange(true)}
                        />
                    </div>
                    <div class="routeSettingItem d-flex flex-column p-r ">
                        <span class="fs75 lh-1 db mb-2 t-6 text-muted">Allowed Retries</span>
                            <Dropdown
                                size="sm"
                                items={$PaymentsInterface.uiData.allowedRetries}
                                required
                                elementClass="fs90"
                                bind:selectedValue={$PaymentsInterface.transaction.allowedRetries}
                                    on:select={async () => {
                                        await $PaymentsInterface.estimateAmountWithLoader(true);
                                        convertSlippageToAmount;
                                    }}
                            /> 
                    </div>
                {/if}
                {#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.UserExchange && $PaymentsInterface.uiData.exchange.exchangeProviders.length}
                    <div class="routeSettingItem d-flex flex-column ">
                        <span class="fs75 lh-1 db mb-2 t-6 text-muted">Exchange User App:</span>
                        <Dropdown
                            size="sm"
                            items={$PaymentsInterface.uiData.exchange.exchangeProviders}
                            itemsConstructor="text:Value,value:ID"
                            itemSelectedKey="Selected"
                            required
                                bind:selectedValue={$PaymentsInterface.transaction.exchangeProviderAppID}
                                on:select={() => $PaymentsInterface.estimateAmountWithLoader(true)}
                        />
                    </div>
                {/if}
                
                {#if !$PaymentsInterface.transaction._fromAccount?.autoReplenish && (!$PaymentsInterface.transaction._fromAccount?.isBB || ($PaymentsInterface.transaction._fromAccount?.isBB && $PaymentsInterface.transaction._toAccount?.isBB))}
                    <div class="routeSettingItem d-flex flex-column">
                        <span class="fs75 lh-1 db mb-2 t-6 text-muted">Transfer Speed:</span>
                        <div class="ps-2">
                            {#if $PaymentsInterface.ui.wizardType == 0 && $PaymentsInterface.transaction._fromAccount?.isBB && $PaymentsInterface.transaction._toAccount?.isBB}
                                <SvgIcon icon="app/pay-bill" size={18} /> Instant
                            {:else}
                                <Dropdown
                                    size="sm"
                                    items={[
                                        { text: 'Fast', value: 3 },
                                        { text: 'Immediate', value: 10 }
                                    ]}
                                    bind:selectedValue={$PaymentsInterface.transaction.speed}
                                    on:select={() => $PaymentsInterface.estimateAmountWithLoader(true)}
                                />
                                <!-- {#if $PaymentsInterface.transactionInput.speed == 3}
                                Fast
                            {:else if $PaymentsInterface.transactionInput.speed == 10}
                                <SvgIcon icon="fire" size={18} /> Immediate
                            {/if} -->
                            {/if}
                        </div>
                    </div>
                {/if}
               
            </div>
        </div>

        {#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi}
            <div class="d-flex flex-column ai-s mt-2">
                {#if $PaymentsInterface.transaction.allowedRetries > 1}
                    <span class="fs75 text-muted db text-center lh-sm nowrap">*  Each retry incurs an extra ~{FormatString.Currency($PaymentsInterface.estimate?.fromFeesFiat)} fee</span>
                    {#if $PaymentsInterface.transaction.allowedRetries === 600}
                        <span class="fs75 text-muted db text-center lh-sm nowrap">** Retry will run for up to 5 hours</span>
                    {/if}
                {/if}
            </div>
        {/if}
    {:else if !$PaymentsInterface.uiData.exchange.directRoute && !$PaymentsInterface.uiData.exchange.exchangeTypes.length}
        <div class="d-flex ai-c jc-c js-c gap-2">
            <SvgIcon icon="warning-red" />
            <span class="t-6 fs110">Exchange provider is not available</span>
        </div>
    {/if}

    {#if fullMode}
        {#if $PaymentsInterface.uiData.exchange.directRoute || (!$PaymentsInterface.uiData.exchange.directRoute && $PaymentsInterface.uiData.exchange.exchangeTypes.length)}
            {#if isBankWithdraw}
                <tr>
                    <td class="wiz_t_etbl_lbl t-6 fs90">Wire Note:</td>
                    <td class="text-start text-lg-end ps-2">
                        <Input componentClass="line text-start text-lg-end" placeholder="Add your note..." size="sm" bind:value={$PaymentsInterface.transaction._wireNote} />
                    </td>
                </tr>
            {/if}
            
            {#if $PaymentsInterface.transaction.gurantee}
                <tr>
                    <td class="wiz_t_etbl_lbl t-6 fs90">Guarantee Rate:</td>
                    <td class="text-start text-lg-start ps-2">
                        <SvgIcon size={18} icon="check-circle-green" />
                    </td>
                </tr>
            {/if}
            {#if $PaymentsInterface.ui.wizardType == 0 && $PaymentsInterface.transaction._fromAccount?.isBB && $PaymentsInterface.transaction._toAccount?.isBB}
                <tr>
                    <td class="wiz_t_etbl_lbl t-6 fs90" style="vertical-align:middle">
                        <SvgIcon size={14} icon="app/pay-bill" />BB Transfer: <Tip title="BB Transfer" text="Making a transfer between two BB powered wallets is fast and cheap." />
                    </td>
                    <td class="text-start text-lg-start ps-2">
                        <SvgIcon size={18} icon="check-circle-green" />
                    </td>
                </tr>
            {/if}
        {/if}

        {#if !$PaymentsInterface.transaction._fromAccount?.autoReplenish && $PaymentsInterface.transaction.speed === 10 && $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi && !$PaymentsInterface.transaction._fromAccount?.isBB}
            <div class="bg-lightgrey b-r p-3 d-flex flex-column gap-1">
                <span class="d-flex ai-s gap-1">
                    <SvgIcon icon="warning-black" className=" text-warning" size={18} />
                    <div class="d-flex flex-column">
                        <span class="fs100 t-6 lh-1 mb-2"
                            >Switching To Trading Wallet <Link
                                className="d-inline-flex float-end fs90 t-4"
                                kind="default"
                                icon="info"
                                size="xs"
                                iconSize={10}
                                text="More"
                                onClick={() => (defiTradingWalletInfoModal = true)}
                            /></span
                        >
                        <span class="fs90 mb-3 lh-sm">Selecting "Immediate" speed on DeFi converts your paying wallet into a DeFi optimized trading wallet. </span>
    
                        <ToggleSwitch required className="fs90" label="I agree and wish to proceed" />
                    </div>
                </span>
            </div>
        {/if}
    {/if}
   
    {#if defiTradingWalletInfoModal}
        <DefiTradingWalletInfoModal bind:open={defiTradingWalletInfoModal} />
    {/if}
{/if}

<style>

@media (min-width: 992px) {
    .routeSettingItem {
        width: 100%;
        min-width: 50px;
       
    }
}

@media (max-width: 991px) {
    .routeSettingItem {
        width: 100%;
    }
}
	/* @media (min-width: 992px) {
		.wiz_t_estimate_tbl_wrp {
			width: 100%;
			max-width: 450px;
            min-width: 300px;
		}
		.wiz_t_estimate_tbl td + td {
			max-width: 180px;
		}
	}

	@media (max-width: 991px) {
		.wiz_t_estimate_tbl_wrp {
			width: 100%;
			max-width: 95%;
		}
		.wiz_t_estimate_tbl {
			display: flex;
			flex-direction: column;
		}
		.wiz_t_estimate_tbl tr {
			display: flex;
			flex-direction: column;
		}
		.wiz_t_etbl_lbl {
			font-size: 11px !important;
		}
		.wiz_t_estimate_tbl td {
			height: auto;
			min-height: 0;
			padding: 3px !important;
		}
		.wiz_t_estimate_tbl td:not(.wiz_t_etbl_lbl) {
			padding-bottom: 10px !important;
		}
	} */
</style>