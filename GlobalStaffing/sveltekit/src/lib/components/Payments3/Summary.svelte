<script lang="ts">
    import { eExchangeProviderType, eDestinationTypes, eProfileSegments } from '$services/misc/types';
    import { PaymentsInterface, eWizardType } from './services';
    import { convertSlippageToAmount } from './Components/RouteSettings.svelte';
    import { FormatString } from '$services/utilities/format';
    import Dropdown from '$elements/Dropdown.svelte';
    import Input from '$elements/Input.svelte';
    import RouteSettings from './Components/RouteSettings.svelte';
    import SvgIcon from '$elements/SvgIcon.svelte';
    import Button from '$elements/Button.svelte';
    import DeFiBadge from '$components/Dashboard/components/DeFiBadge.svelte';
    import Tip from '$elements/Tip.svelte';
	import Note from '$components/elements/Note.svelte';
	import { slide } from 'svelte/transition';

    $: isBankWithdraw =
		($PaymentsInterface.transaction._destinationProfile?.type == eDestinationTypes.Exchange && $PaymentsInterface.transaction._destinationProfile?.segment == eProfileSegments.Bank) ||
		($PaymentsInterface.ui.settings.isSpritz && $PaymentsInterface.transaction._destinationProfile?.type == eDestinationTypes.SpritzBank);

    $: currentState = $PaymentsInterface.estimate && !$PaymentsInterface.estimate._loading ? 'estimate' : 'guide';
</script>

<!-- <h6 class="fs110 m-0 p-0">Transfer Estimates</h6> -->

<div id="paymentsSummary" class="d-flex flex-column gap-2 w100 bg-frame b-r ss">
    {#each [currentState] as state (state)}
        <div transition:slide={{duration: 100}} class="d-flex flex-column">
            {#if state === 'estimate'}
                <div class="d-flex flex-column gap-2 p-4 pb-2">
                    <div class="d-flex flex-row gap-2 ai-s">
                        <span class="t-6 lh-sm mb-1 p-0">Sending</span>
                        {#if $PaymentsInterface.transaction._fromAccount?.autoReplenish}
                            <div class="ms-auto">
                                <DeFiBadge />
                            </div>
                        {/if}
                    </div>

                    <div class="d-flex flex-row gap-1 ai-s">
                        <div class="d-flex flex-row gap-2 ai-s align-self-start">
                            <SvgIcon size={20} showCoinCode={false} coinCode={$PaymentsInterface.estimate?.CoinFrom?.coinCode} />
                        </div>
                        <span class="d-flex flex-column pt-0">
                            <span class="fs90 lh-sm wb-all">{$PaymentsInterface.transaction._fromAccount?.displayName}</span>
                            <span class="fs70 lh-md">Network: {$PaymentsInterface.estimate?.CoinFrom?.network}</span>
                            
                        </span>

                        <div class="d-flex flex-column ms-auto text-end nowrap">
                            <span class="fs100 t-6 lh-sm">
                                {FormatString.Currency($PaymentsInterface.estimate?.fromAmount, {
                                    currency: $PaymentsInterface.estimate?.CoinFrom?.coinCode,
                                    forceCrypto: true
                                })}
                            </span>
                            <span class="fs90">~{FormatString.Currency($PaymentsInterface.estimate?.fromAmountFiatTotal)}</span>

                            <span class="fs75  lh-md">
                                Fee: ~{FormatString.Currency($PaymentsInterface.estimate?.fromFeesFiat)}
                            </span>
                        </div>
                    </div>
                </div>

                <hr class="mb-3 mt-3 p-0">

                <div class="d-flex flex-column gap-2 p-4 pt-2">
                    <div class="d-flex flex-row gap-2 ai-s">
                        <span class="t-6 lh-sm mb-1 p-0">Receiving</span>
                        {#if $PaymentsInterface.transaction._fromAccount?.autoReplenish}
                            <div class="ms-auto">
                                <DeFiBadge />
                            </div>
                        {/if}
                    </div>
                    {#if $PaymentsInterface.estimate}
                    <div class="d-flex flex-row gap-1 ai-s">
                        {#if $PaymentsInterface.ui.wizardType == 0}
                
                            <div class="d-flex flex-row gap-2 ai-s align-self-start">
                                <SvgIcon size={20} showCoinCode={false} coinCode={$PaymentsInterface.estimate.CoinTo?.coinCode} />
                            </div>
                            <span class="d-flex flex-column ">
                                <span class="fs90 lh-sm wb-all">{$PaymentsInterface.transaction._toAccount?.displayName}</span>
                                <span class="fs70 lh-md">Network: {$PaymentsInterface.estimate.CoinTo?.network}</span>
                            </span>
                            <div class="d-flex flex-column ms-auto text-end nowrap">
                                <span class="fs100 t-6 lh-sm">
                                    {FormatString.Currency($PaymentsInterface.estimate.toAmount, {
                                        currency: $PaymentsInterface.estimate.CoinTo?.coinCode,
                                        forceCrypto: true
                                    })}
                                </span>
                                <span class="fs90">~{FormatString.Currency($PaymentsInterface.estimate.toAmountFiatTotal)}</span>
                                
                                <span class="fs75  lh-md" style="margin-top:2px;">
                                    Fee: ~{FormatString.Currency($PaymentsInterface.estimate.toFees)}
                                    {#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi}
                                        <Button
                                            icon="refresh"
                                            size="xxxs"
                                            kind="default round"
                                            tip="Refresh Estimate"
                                            iconSize={8}
                                            className="p-0 mt--1"
                                            style="height:15px;"
                                            onClick={async () => {
                                                await $PaymentsInterface.estimateAmountWithLoader(true);
                                                convertSlippageToAmount;
                                            }}
                                        />
                                    {/if}
                                </span>

                            </div>
                        {:else if $PaymentsInterface.ui.wizardType === eWizardType.Pay || $PaymentsInterface.ui.wizardType == eWizardType.Withdraw}
                            {#if isBankWithdraw}
                                <div class="acc_i_c br-100 d-flex ai-c jc-c flex-shrink-0 text-white" style="width:35px; height:35px;">
                                    <SvgIcon icon="bank" size={16} />
                                </div>
                            {:else if $PaymentsInterface.ui.settings.isSpritz}
                                <span class="d-flex ai-c jc-c bg-primary p-2 br-100">
                                    <SvgIcon size={14} className="bg-primary-text" icon="bank" />
                                </span>
                            {:else}
                                <SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.estimate.CoinTo?.coinCode} />
                            {/if}
                            <div class="d-flex flex-column">
                                {#if $PaymentsInterface.ui.settings.ignoreRecipient}
                                    <span class="fs110 lh-1 mb-1">{$PaymentsInterface.transaction._destinationProfile?.toCoinCode}</span>
                                {:else}
                                    <span class="fs110 lh-1 mb-1 wb-all">{$PaymentsInterface.transaction._destinationProfile?.name}</span>
                                {/if}
                                <!-- {#if isBankWithdraw}
                                    <span class="db fs85 lh-1 nowrap">
                                        {$PaymentsInterface.recipient.data.recipients[0].bankAccountNum} |
                                        {$PaymentsInterface.recipient.data.recipients[0].bankFirstName}
                                        {$PaymentsInterface.recipient.data.recipients[0].bankLastName}
                                    </span>
                                {:else} -->
                                <span class="fs80 lh-1 wb-all overflow-y-h" style="max-height:24px;">
                                    {#if $PaymentsInterface.ui.settings.isSpritz}
                                        {$PaymentsInterface.transaction._destinationProfile?.description}
                                    {:else if $PaymentsInterface.transaction._destinationProfile?.toAddress}
                                        {$PaymentsInterface.transaction._destinationProfile?.toAddress}
                                    {:else if !$PaymentsInterface.transaction._destinationProfile?.toAddress && $PaymentsInterface.transaction._dynamicWalletAddress}
                                        {$PaymentsInterface.transaction._dynamicWalletAddress} (DYNAMIC)
                                    {/if}
                                </span>
                                {#if $PaymentsInterface.transaction._destinationProfile?.destinationTransactionNote}
                                    <span class="fs80 lh-sm wb-all overflow-y-h" style="max-height:24px;">Destination Tag: {$PaymentsInterface.transaction._destinationProfile?.destinationTransactionNote}</span>
                                {/if}
                                <!-- {/if} -->
                            </div>
                            <div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
                                <h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.estimate.toAmountFiatTotal)}</h6>
                                <span class="fs100 t-6 lh-1">
                                    {FormatString.Currency($PaymentsInterface.estimate.toAmount, {
                                        currency: $PaymentsInterface.estimate.CoinTo?.coinCode,
                                        forceCrypto: true
                                    })}
                                </span>
                                <span class="fs85 t-i lh-1 mt-1 d-fle ai-c jc-c">
                                    Fee: {FormatString.Currency($PaymentsInterface.estimate.toFees)}
                                    {#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi}
                                        <Button
                                            icon="refresh"
                                            size="xxxs"
                                            kind="default round"
                                            tip="Refresh Estimate"
                                            iconSize={10}
                                            className="p-0"
                                            style="height:17px;"
                                            onClick={async () => {
                                                await $PaymentsInterface.estimateAmountWithLoader(true);
                                                convertSlippageToAmount;
                                            }}
                                        />
                                    {/if}
                                </span>
                            </div>
                        {/if}
                        </div>
                    {/if}
                </div>
            {:else}
                <div class="d-flex flex-column gap-1 ai-s w100">
                    <span class="t-6 lh-sm mb-1 p-0 fs110 d-flex jc-between ai-c gap-1 w100 p-4 bb-1">
                        Transfer from Wallet to Wallet
                        <SvgIcon icon="exchange" size={16} />
                    </span>
                    <div class="d-flex flex-column gap-1 p-4 fs95 t-4">
                        <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                            {#if $PaymentsInterface.transaction._fromAccount?.id}
                                <SvgIcon icon="check" size={20} className="svg-success"/>
                            {:else}
                                <span class="b-2 lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-muted" style="width:20px; height:20px;">1</span>
                            {/if}
                            <span class="lh-sm" style="padding-top:2px;">Select your Source Wallet</span>
                        </span>
                        <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                            {#if $PaymentsInterface.transaction._toAccount?.id}
                                <SvgIcon icon="check" size={20} className="svg-success"/>
                            {:else}
                                <span class="b-2 lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-muted" style="width:20px; height:20px;">2</span>
                            {/if}
                            <span class="lh-sm" style="padding-top:2px;">Select your Destination Wallet</span>
                        </span>
                        <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                            {#if $PaymentsInterface.transaction.fromAmount}
                                <SvgIcon icon="check" size={20} className="svg-success"/>
                            {:else}
                                <span class="b-2 lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-muted" style="width:20px; height:20px;">3</span>
                            {/if}
                            <span class="lh-sm" style="padding-top:2px;">Enter the Amount to transfer</span>
                        </span>
                        <Note kind="info" showBackground={true} iconSize={15} title="Receive Exact Amount Setting" text='Enable "Receive Exact Amount" to guarantee the exact amount received.' className="fs95 mt-2" />
                    </div>
                </div>
            {/if}
        </div>
    {/each}
</div>

<div id="paymentsSummary" class="d-flex flex-column gap-2 w100 p-0">
    {#each [1] as x (x)}
        <div transition:slide={{duration: 300}}>
            <RouteSettings />
        </div>
    {/each}
</div>

<style>
    .routeSettings tr td {padding:3px 0;}
</style>