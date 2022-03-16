<script type="ts">
    import { onMount } from 'svelte';
    import {
        SvgIcon,
        Toggle,
        ToggleSwitch,
        ToggleButton,
        Input,
        Dropdown,
        SectionReveal,
        Steps,
        Step,
        Tip,
        Button,
        ModalHandler,
        Label,
    } from '../../services/elements';

    export let PaymentsInterface: any = [];
    export let payments: any = [];

    let revealAdvanced = false;
</script>

<div id="wiz_transfer" class="row g-3">
    {#if $PaymentsInterface.ui.wizardStep == 1}
        <div class="col-12">
            <Dropdown
                size="xl"
                search
                required
                placeholder="Select Source"
                accounts={$PaymentsInterface.objects.fromAccounts}
                label="From"
                bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID}
                on:select={() => payments.wizardAccounts(1)} />
        </div>
        <div class="col-12">
            <Dropdown
                size="xl"
                search
                required
                placeholder="Select Destination"
                accounts={$PaymentsInterface.objects.toAccounts}
                label="To"
                bind:selectedValue={$PaymentsInterface.transactionInput.toAccountID}
                on:select={() => payments.wizardAccounts(2)} />
        </div>
    {:else if $PaymentsInterface.ui.wizardStep == 2}
        <div class="col-12">
            <div class="w100 p-r">
                <Input
                    id="wiz_amount"
                    size="xxl"
                    autofocus
                    placeholder="Amount {$PaymentsInterface.transactionInput.coinCurrency}"
                    disableAutocomplete
                    bind:value={$PaymentsInterface.transactionInput.amount}
                    format={$PaymentsInterface.ui.amountFormat} />

                <!-- <Button
                    icon="transaction"
                    kind="default"
                    iconSize="xs"
                    iconClass="r90"
                    size="lg"
                    className="wiz_am_sw gsContextMenu p-a z3"
                    onClick={() => payments.swapCurrency()} /> -->
                {#if $PaymentsInterface.objects.availableAssets.length > 1}
                    <Dropdown
                        className="p-a wa wiz_cc_dd ghost"
                        height={58}
                        items={$PaymentsInterface.objects.availableAssets}
                        bind:selectedValue={$PaymentsInterface.transactionInput.coinCurrency}
                        on:select={() => payments.changeCoinCurrency()} />
                {/if}
            </div>
        </div>
        {#if $PaymentsInterface.transactionInput.direction == 1}
            <div class="col-12">
                <div class="d-flex flex-row gap-1 align-items-center justify-content-center">
                    <Toggle
                        text="25%"
                        size="xs"
                        kind="pill"
                        onClick={() => payments.prefillAmount(25)} />
                    <Toggle
                        text="50%"
                        size="xs"
                        kind="pill"
                        onClick={() => payments.prefillAmount(50)} />
                    <Toggle
                        text="75%"
                        size="xs"
                        kind="pill"
                        onClick={() => payments.prefillAmount(75)} />
                    <Toggle
                        text="100%"
                        size="xs"
                        kind="pill"
                        onClick={() => payments.prefillAmount(100)} />
                    <Toggle
                        text="DUST"
                        size="xs"
                        kind="pill"
                        onClick={() => payments.prefillAmount(-100)} />
                </div>
            </div>
        {/if}
        <SectionReveal bind:reveal={revealAdvanced}>
            <div class="row g-2">
                <div class="col-6">
                    <Dropdown label="Guarantee Rate" />
                </div>
                <div class="col-6">
                    <Dropdown label="Transaction Speed" />
                </div>
            </div>
        </SectionReveal>
    {/if}
</div>

<style>
    :global(.wiz_am_sw) {
        position: absolute;
        top: calc(50% - 25px);
        right: 0;
    }

    :global(.wiz_cc_dd) {
        top: 0;
        right: 0;
    }
</style>
