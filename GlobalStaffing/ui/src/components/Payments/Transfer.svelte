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
                bind:selectedValue={$PaymentsInterface.transactionInput.toAccountID} />
        </div>
    {:else if $PaymentsInterface.ui.wizardStep == 2}
        <div class="col-12 p-r">
            <Input
                size="xxl"
                autofocus
                placeholder="Amount"
                disableAutocomplete
                format={$PaymentsInterface.ui.amountFormat} />

            <Button
                icon="transaction"
                kind="default"
                iconSize="xs"
                iconClass="r90"
                size="lg"
                className="wiz_am_sw gsContextMenu p-a z3" />
        </div>
        {#if $PaymentsInterface.transactionInput.direction == 1}
            <div class="col-12">
                <div class="d-flex flex-row gap-1 align-items-center justify-content-center">
                    <Toggle text="25%" size="xs" kind="pill" selectedValue={25} />
                    <Toggle text="50%" size="xs" kind="pill" selectedValue={50} />
                    <Toggle text="75%" size="xs" kind="pill" selectedValue={75} />
                    <Toggle text="100%" size="xs" kind="pill" selectedValue={100} />
                    <Toggle text="DUST" size="xs" kind="pill" selectedValue={-100} />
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
</style>
