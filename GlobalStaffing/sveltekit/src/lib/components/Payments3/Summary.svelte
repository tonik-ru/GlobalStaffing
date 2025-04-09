<script lang="ts">
    import { eExchangeProviderType, eDestinationTypes, eProfileSegments } from '$services/misc/types';
    import { PaymentsInterface, eWizardType, NewProfile } from './services';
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
    import { scale } from 'svelte/transition';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import WalletAddress from '$components/elements/WalletAddress.svelte';

    export let device: 'mobile' | 'desktop' = 'desktop';

    $: isBankWithdraw =
		($PaymentsInterface.transaction._profile?.type == eDestinationTypes.Exchange && $PaymentsInterface.transaction._profile?.segment == eProfileSegments.Bank) ||
		($PaymentsInterface.ui.settings.isSpritz && $PaymentsInterface.transaction._profile?.type == eDestinationTypes.SpritzBank);

    $: hasEstimate = $PaymentsInterface.estimate && !$PaymentsInterface.estimate._loading;
</script>

<!-- <h6 class="fs110 m-0 p-0">Transfer Estimates</h6> -->

<div id="paymentsSummary" class="d-flex flex-column gap-2 w100 bg-frame-alt b-r ss">
    {#if hasEstimate}
        <div  class="d-flex flex-column gap-2 p-4 pb-2">
            <div class="d-flex flex-row gap-2 ai-s">
                <span class="t-6 lh-sm mb-2 p-0">Sending</span>
                {#if $PaymentsInterface.transaction._fromAccount?.autoReplenish}
                    <div class="ms-auto">
                        <DeFiBadge />
                    </div>
                {/if}
            </div>

            <div class="d-flex flex-row gap-2 ai-s">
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

        <hr class="mb-2 mt-2 p-0">

        <div  class="d-flex flex-column gap-2 p-4 pt-2">
            <div class="d-flex flex-row gap-2 ai-s">
                <span class="t-6 lh-sm mb-2 p-0">Receiving</span>
                {#if $PaymentsInterface.transaction._fromAccount?.autoReplenish}
                    <div class="ms-auto">
                        <DeFiBadge />
                    </div>
                {/if}
            </div>
            {#if $PaymentsInterface.estimate}
            <div class="d-flex flex-row gap-2 ai-s">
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
                    <div class="d-flex flex-column gap-2 ai-s flex-1">
                        <span class="fs90 lh-md t-5 d-flex flex-row gap-2 ai-s"><SvgIcon icon="outline/users" size={14} /><span class="text-break p-r lh-sm" style="margin-left:2px; ">{$PaymentsInterface.recipient.name}</span></span>
                        <div class="d-flex flex-row gap-2 ai-s">
                            {#if isBankWithdraw}
                                <div class="d-flex flex-row gap-21 ai-s align-self-start">
                                    <SvgIcon size={16} icon="bank" />
                                </div>
                            {:else if $PaymentsInterface.ui.settings.isSpritz}
                                <div class="d-flex flex-row gap-2 ai-s align-self-start">
                                    <SvgIcon size={16} icon="bank" />
                                </div>
                            {:else}
                                <div class="d-flex flex-row gap-2 ai-s align-self-start">
                                    <SvgIcon size={16} showCoinCode={false} coinCode={$PaymentsInterface.transaction._profile?.toCoinCode} />
                                </div>
                            {/if}
        
                            <span class="d-flex flex-column gap-1">
                                {#if $PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient}
                                    <span class="fs90 lh-sm wb-all">{$PaymentsInterface.transaction._profile?.toCoinCode}</span>
                                    {#if $PaymentsInterface.transaction._profile?.toAddress}
                                        <span class="fs90 lh-md d-flex flex-row gap-1 ai-c t-5"><WalletAddress shorten iconSize={10} className="ms-0" componentClass="lh-1 p-0 fs100 bg-none" address={$PaymentsInterface.transaction._profile?.toAddress} coinCode={$PaymentsInterface.estimate.CoinTo?.coinCode} network={$PaymentsInterface.estimate.CoinTo?.network} /></span>
                                    {/if}
                                {:else if $PaymentsInterface.transaction?._profile?.name}
                                    <span class="fs90 lh-sm wb-all">{$PaymentsInterface.transaction._profile.name}</span>
                                    {#if $PaymentsInterface.ui.settings.paymentWizard.dynamicAddress && $NewProfile.toAddress}
                                        <span class="fs90 lh-md d-flex flex-row gap-1 ai-c t-5"><WalletAddress shorten iconSize={10} className="ms-0" componentClass="lh-1 p-0 fs100 bg-none" address={$NewProfile.toAddress} coinCode={$PaymentsInterface.estimate.CoinTo?.coinCode} network={$PaymentsInterface.estimate.CoinTo?.network} /></span>
                                    {/if}
                                {/if}
                                <span class="fs70 lh-md">Network: {$PaymentsInterface.estimate.CoinTo?.network}</span>
                            </span>
     
                        </div>
                    </div>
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
                {/if}
                </div>
            {/if}
        </div>
    {:else if $PaymentsInterface.estimate?._loading}
        <div id="paymentsSummaryLoading" class="d-flex flex-column gap-1 ai-s w100">
            <div class="d-flex flex-column gap-2 ai-s p-4">
                <span class="t-6 lh-sm mb-2 p-0">Sending</span>
                <ContentLoader height="15" width="150" />
                <ContentLoader height="15" width="80" />
            </div>
            <hr class="mb-2 mt-2 p-0 w100"> 
            <div class="d-flex flex-column gap-2 ai-s p-4">
                <span class="t-6 lh-sm mb-2 p-0">Receiving</span>
                <ContentLoader height="15" width="150" />
                <ContentLoader height="15" width="80" />
            </div>
        </div>
    {:else if device === 'desktop'}
        <div in:scale={{start:0.99}} class="d-flex flex-column gap-1 ai-s w100">
            {#if $PaymentsInterface.ui.wizardType === eWizardType.Transfer}
                <span class="t-6 lh-sm mb-0 p-0 fs110 d-flex jc-between ai-c gap-1 w100 p-4 pb-2 ">
                    Transfer from Wallet to Wallet
                    <SvgIcon icon="exchange" size={16} />
                </span>
                <div class="d-flex flex-column gap-1 p-4 pt-3 fs95 t-4">
                    <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                        {#if $PaymentsInterface.transaction._fromAccount?.id}
                            <SvgIcon icon="check-circle-green" size={20} className="svg-success"/>
                        {:else}
                            <span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">1</span>
                        {/if}
                        <span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your source wallet</span>
                    </span>
                    <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                        {#if $PaymentsInterface.transaction._toAccount?.id}
                            <SvgIcon icon="check-circle-green" size={20} className="svg-success"/>
                        {:else}
                        <span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
                        {/if}
                        <span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your destination wallet</span>
                    </span>
                    <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                        {#if $PaymentsInterface.transaction.fromAmount && $PaymentsInterface.transaction.fromAmount > 0 }
                            <SvgIcon icon="check-circle-green" size={20} className="svg-success"/>
                        {:else}
                            <span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">3</span>
                        {/if}
                        <span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter the amount to transfer</span>
                    </span>
                    <Note kind="info" showBackground={true} iconSize={15} title="Receive Exact Amount Setting" text='Enable "Receive Exact Amount" to guarantee the exact amount received.' className="fs95 mt-3" />
                </div>
            {:else if $PaymentsInterface.ui.wizardType === eWizardType.Pay}
                <span class="t-6 lh-sm mb-0 p-0 fs110 d-flex jc-between ai-c gap-1 w100 p-4 pb-2 ">
                    Pay to Recipient
                    <SvgIcon icon="bolt" size={16} />
                </span>
                <div class="d-flex flex-column gap-1 p-4 pt-3 fs95 t-4">
                    <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                        {#if $PaymentsInterface.transaction.fromAccountID}
                            <SvgIcon icon="check-circle-green" size={20} className="svg-success"/>
                        {:else}
                            <span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">1</span>
                        {/if}
                        <span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your source wallet</span>
                    </span>
                    {#if !$PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient && !$PaymentsInterface.ui.settings.paymentWizard.dynamicAddress}
                        <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                                {#if $PaymentsInterface.recipient?.id}
                                    <SvgIcon icon="check-circle-green" size={20} className="svg-success"/>
                                {:else}
                                    <span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
                                {/if}
                                <span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select recipient</span>
                        </span>
                            <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                                {#if $PaymentsInterface.transaction.toProfileID}
                                    <SvgIcon icon="check-circle-green" size={20} className="svg-success"/>
                                {:else}
                                    <span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
                                {/if}
                                <span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select destination</span>
                            </span>
                    {:else}
                        <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                            {#if $PaymentsInterface.recipient?.id}
                                <SvgIcon icon="check-circle-green" size={20} className="svg-success"/>
                            {:else}
                                <span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
                            {/if}
                            <span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select recipient</span>
                        </span>
                        <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                            {#if $PaymentsInterface.transaction.toProfileID}
                                <SvgIcon icon="check-circle-green" size={20} className="svg-success"/>
                            {:else}
                                <span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
                            {/if}
                            <span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select destination</span>
                        </span>
                        <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                            {#if $PaymentsInterface.ui.settings.paymentWizard.dynamicAddress && $NewProfile.toAddress}
                                <SvgIcon icon="check-circle-green" size={20} className="svg-success"/>
                            {:else}
                                <span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
                        {/if}
                        <span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter recipient's wallet details</span>
                    </span>
                    {/if}
                    <span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
                        {#if $PaymentsInterface.transaction.fromAmount && $PaymentsInterface.transaction.fromAmount > 0 }
                            <SvgIcon icon="check-circle-green" size={20} className="svg-success"/>
                        {:else}
                        <span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">3</span>
                        {/if}
                        <span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter the amount to transfer</span>
                    </span>
                    <Note kind="info" showBackground={true} iconSize={15} title="Receive Exact Amount Setting" text='Enable "Receive Exact Amount" to guarantee the exact amount received.' className="fs95 mt-3" />
                </div>
            {/if}
        </div>
    {/if}
</div>

<div id="paymentsSummary" class="d-flex flex-column gap-2 w100 p-0">
    <RouteSettings />
</div>

<style>
    @media (min-width: 992px) {
        #paymentsSummaryLoading {
            min-height: 271px;
        }
    }
</style>