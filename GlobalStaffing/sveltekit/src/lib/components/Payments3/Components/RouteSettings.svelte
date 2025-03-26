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
    import Note from '$elements/Note.svelte';
    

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
		($PaymentsInterface?.profile?.type == eDestinationTypes.Exchange && $PaymentsInterface?.profile?.segment == eProfileSegments.Bank) ||
		($PaymentsInterface.ui.settings.isSpritz && $PaymentsInterface?.profile?.type == eDestinationTypes.SpritzBank);


    	
	$: dexImpact =
		$PaymentsInterface.estimate ? (($PaymentsInterface.estimate.lossAmountFiat + $PaymentsInterface.estimate.fromFeesFiat) * 100) /
			$PaymentsInterface.estimate.fromAmountFiatTotal : 0;
</script>

{#if $PaymentsInterface.estimate}

    {#if $PaymentsInterface.estimate.CoinTo?.coinCode === 'XRP' && $PaymentsInterface.estimate.CoinFrom.coinCode === 'XRP'}
        <div class="wiz_transfer_estimate_ft_nb">
            <Note title="Incompatible Route" className="bg-white ss fs85" iconSize={14} text="Currently, we don't support transfers between XRP wallets. Please choose a different coin for the source of your transfer." kind="danger" />
        </div>
    {:else}

        <div class="d-flex flex-column gap-2 w100 ">
            <div class="d-flex flex-column gap-1 w100">
                {#if !$PaymentsInterface.uiData.exchange.directRoute && $PaymentsInterface.uiData.exchange.exchangeTypes.length}
                    <div class="d-flex flex-row routeSettingItem" >
                        <span class="fs75 lh-1 db mb-2 t-6 text-muted routeSettingItemLabel">Swapping Route</span>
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
                        <div class="routeSettingItem d-flex flex-row ">
                            <span class="fs75 lh-1 db mb-2 t-6 text-muted routeSettingItemLabel">Slippage Tolerance</span>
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
                                className="w100"
                                inputSize="sm"
                                inputSuffixSymbol="%"
                                on:set={() => handleSlippageChange(true)}
                            />
                        </div>
                        <div class="routeSettingItem d-flex flex-row ">
                            <span class="fs75 lh-1 db mb-2 t-6 text-muted routeSettingItemLabel">Allowed Retries</span>
                            <div class="d-flex flex-column gap-0 w100">
                                <Dropdown
                                    size="sm"
                                    items={$PaymentsInterface.uiData.allowedRetries}
                                    required
                                    elementClass="fs90"
                                    className=""
                                    bind:selectedValue={$PaymentsInterface.transaction.allowedRetries}
                                        on:select={async () => {
                                            await $PaymentsInterface.estimateAmountWithLoader(true);
                                            convertSlippageToAmount;
                                        }}
                                /> 

                                {#if $PaymentsInterface.transaction.allowedRetries > 1}
                                    <div class="d-flex flex-column ai-s mt-1">
                                            <span class="fs70 text-muted db text-center lh-md nowrap">*  Each retry incurs an extra ~<span class="t-6 text-default">{FormatString.Currency($PaymentsInterface.estimate?.fromFeesFiat)}</span> fee</span>
                                            {#if $PaymentsInterface.transaction.allowedRetries === 600}
                                                <span class="fs70 text-muted db text-center lh-sm nowrap">** Retry will run for up to 5 hours</span>
                                            {/if}
                                    </div>
                                {/if}
                            </div>
                        </div>
                    {/if}
                    {#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.UserExchange && $PaymentsInterface.uiData.exchange.exchangeProviders.length}
                        <div class="routeSettingItem d-flex flex-row ">
                            <span class="fs75 lh-1 db mb-2 t-6 text-muted routeSettingItemLabel">Exchange App</span>
                            <Dropdown
                                size="sm"
                                items={$PaymentsInterface.uiData.exchange.exchangeProviders}
                                itemsConstructor="text:Value,value:ID"
                                itemSelectedKey="Selected"
                                elementClass="fs90"
                                required
                                    bind:selectedValue={$PaymentsInterface.transaction.exchangeProviderAppID}
                                    on:select={() => $PaymentsInterface.estimateAmountWithLoader(true)}
                            />
                        </div>
                    {/if}

                    {#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi && $PaymentsInterface.estimate.lossAmountFiat}
                        <div class="routeSettingItem d-flex flex-row ">
                            <span class="fs75 lh-1t-6 text-muted routeSettingItemLabel d-flex ai-c jc-s gap-1 p-r" style="margin-top:-7px;">
                                <span class="t-6">
                                    DEX Loss
                                </span>
                                <Tip size={12} title="DEX Loss"text="The DEX Loss is the amount of crypto that is lost in the exchange process. This is due to the fact that the exchange rate is not 1:1. The DEX Loss is calculated based on the current market price of the crypto you are exchanging."/>
                            </span>
                                 
                            <div class="d-flex flex-row gap-3 pt-1 w100 ai-c jc-s">

                                <span class="fs90 t-6">
                                    ~{FormatString.Currency($PaymentsInterface.estimate.lossAmountFiat)}
                                </span>
                               
                                <span class="fs85 d-flex ms-auto p-r" style="margin-top:-1px;">
                                    <span class="d-flex ai-c jc-e gap-1 text-muted fs90 me-2">Impact</span>
                                    
                                        <span class="br-100 t-5 fs90" style="padding:2px 5px;"
                                        class:bg-default={dexImpact <= 1}
                                        class:text-default={dexImpact <= 1}
                                        class:bg-danger={dexImpact > 4}
                                        class:bg-danger-text={dexImpact > 4}
                                        class:bg-warning={dexImpact > 1 && dexImpact <= 4}
                                        class:bg-warning-text={dexImpact > 1 && dexImpact <= 4}>~{Math.abs(dexImpact).toFixed(2)}% </span>
                                </span>
                            </div>
                        </div>
                    {/if}

                    
                    {#if !$PaymentsInterface.transaction._fromAccount?.autoReplenish && (!$PaymentsInterface.transaction._fromAccount?.isBB || ($PaymentsInterface.transaction._fromAccount?.isBB && $PaymentsInterface.transaction._toAccount?.isBB))}
                        <div class="routeSettingItem d-flex flex-row ">
                            <span class="fs75 lh-1 db mb-2 t-6 text-muted routeSettingItemLabel">Transfer Speed</span>
                            {#if $PaymentsInterface.ui.wizardType == 0 && $PaymentsInterface.transaction._fromAccount?.isBB && $PaymentsInterface.transaction._toAccount?.isBB}
                                <span class="d-flex ai-c jc-s gap-1 lh-1 t-5 fs90 bba-primary"><SvgIcon icon="bolt" size={14} /> Instant</span>
                            {:else}
                                <Dropdown
                                    size="sm"
                                    elementClass="fs90"
                                    items={[
                                        { text: 'Fast', value: 3 },
                                        { text: 'Immediate', value: 10 }
                                    ]}
                                    bind:selectedValue={$PaymentsInterface.transaction.speed}
                                    on:select={() => $PaymentsInterface.estimateAmountWithLoader(true)}
                                />
                            {/if}
                        </div>
                    {/if}
                {/if}
                {#if $PaymentsInterface.uiData.exchange.directRoute || (!$PaymentsInterface.uiData.exchange.directRoute && $PaymentsInterface.uiData.exchange.exchangeTypes.length)}
                    <div class="d-flex flex-row routeSettingItem" >
                        <span class="fs75 lh-1 db mb-2 t-6 text-muted routeSettingItemLabel">{$PaymentsInterface.transaction.fromCoin.coinCode === $PaymentsInterface.transaction.toCoin.coinCode ? 'Route' : 'Swapping Route'}</span>
                        {#if $PaymentsInterface.uiData?.exchange?.exchangeTypes?.length}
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
                        {:else if $PaymentsInterface.uiData.exchange.directRoute}
                            <span class="d-flex ai-c jc-s gap-1 lh-1 t-5 fs90 "><SvgIcon icon="check-circle-green" size={14} /> Instant Transfer</span>
                        {/if}
                    </div>
                    {#if isBankWithdraw}
                        <div class="routeSettingItem d-flex flex-row ">
                            <span class="fs75 lh-1 db mb-2 t-6 text-muted routeSettingItemLabel">Wire Note</span>
                            <Input placeholder="Add note..." size="sm" bind:value={$PaymentsInterface.transaction._wireNote} />
                        </div>
                    {/if}
                    
                    {#if $PaymentsInterface.transaction.gurantee}
                        <div class="routeSettingItem d-flex flex-row ">
                            <span class="fs75 lh-1 db mb-2 t-6 text-muted routeSettingItemLabel">Guarantee Rate</span>
                            <span class="d-flex ai-c jc-s gap-1 lh-1 t-5 fs90 "><SvgIcon icon="check-circle-green" size={14} /> Guaranteed</span>
                        </div>
                    {/if}
                    {#if $PaymentsInterface.ui.wizardType == 0 && $PaymentsInterface.transaction._fromAccount?.isBB && $PaymentsInterface.transaction._toAccount?.isBB}
                        <div class="routeSettingItem d-flex flex-row ">
                            <span class="fs75 lh-1 d-flex ai-c jc-s gap-1 mb-2 t-6 text-muted routeSettingItemLabel">
                                BB Transfer <Tip title="BB Transfer" text="Making a transfer between two BB powered wallets is fast and cheap." size={11} />
                            </span>
                            <span class="d-flex ai-c jc-s gap-1 lh-1 t-5 fs90 "><SvgIcon icon="check-circle-green" size={14} /> BB Instant Transfer</span>
                        </div>
                    {/if}
                {/if}
                {#if $PaymentsInterface?.profile && $PaymentsInterface.profile.toCoinCode === 'XRP'}
                    <div class="routeSettingItem d-flex flex-row ">
                        <span class="fs75 lh-1 db mb-2 t-6 text-muted routeSettingItemLabel" data-tip="Exchanges need a destination tag for transaction identification. If transferring to a ledger, it's not needed. Otherwise, it's required.">Destination Tag (MEMO)</span>
                        <Input  placeholder="" size="sm" bind:value={$PaymentsInterface.profile.destinationTransactionNote} />
                    </div>
                {/if}

            </div>
        </div>
        {#if !$PaymentsInterface.transaction._fromAccount?.autoReplenish && $PaymentsInterface.transaction.speed === 10 && $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi && !$PaymentsInterface.transaction._fromAccount?.isBB}
            <div class="d-flex flex-column gap-1 fs90 mt-4 bt-1 pt-4">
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
                        <span class="fs90 mb-3 lh-sm text-neutral">Selecting "Immediate" speed on DeFi converts your paying wallet into a DeFi optimized trading wallet. </span>
    
                        <ToggleSwitch required className="fs90 t-6" label="I agree and wish to proceed" />
                    </div>
                </span>
            </div>
        {/if}

        {#if !$PaymentsInterface.uiData.exchange.directRoute && !$PaymentsInterface.uiData.exchange.exchangeTypes.length}
            <div class="d-flex ai-c jc-c js-c gap-2">
                <SvgIcon icon="warning-red" />
                <span class="t-6 fs110">Exchange provider is not available</span>
            </div>
        {/if}
    
        {#if defiTradingWalletInfoModal}
            <DefiTradingWalletInfoModal bind:open={defiTradingWalletInfoModal} />
        {/if}
    {/if}

{/if}

<style>

@media (min-width: 992px) {
    .routeSettingItem {
        width: 100%;
        min-width: 50px;
    }

    .routeSettingItemLabel {width:130px; padding-top:1em; flex:1; max-width:130px; min-width:130px;}
}

@media (max-width: 991px) {
    .routeSettingItem {
        width: 100%;
    }

    .routeSettingItemLabel {width:100%;}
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