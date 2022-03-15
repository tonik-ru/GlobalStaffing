<script type="ts">
    import { onMount } from 'svelte';
    import {
        SvgIcon,
        Modal,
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
        <div class="col-12">
            <Input
                size="xxl"
                autofocus
                placeholder="Amount"
                format={$PaymentsInterface.ui.amountFormat} />
        </div>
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
