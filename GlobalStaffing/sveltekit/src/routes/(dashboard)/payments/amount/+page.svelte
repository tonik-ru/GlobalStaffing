<script lang="ts">
    import type { PageData } from './$types';

    export let data: PageData;

    $: feeDeductionModeText = $PaymentsInterface.ui.wizardStepsBar.transfer[$PaymentsInterface.transactionInput.direction - 1]?.text || '';
</script>

<div class="d-flex flex-column gap-1 ai-c jc-c mw100">
    <ToggleButton
        nav
        className="AlignCenter"
        iconPosition="left"
        iconSize={18}
        disabled={!$PaymentsInterface.ui.enableModifyDirection || $WizardLoading}
        items={$PaymentsInterface.ui.wizardStepsBar.transfer}
        bind:selectedValue={$PaymentsInterface.transactionInput.direction}
        on:select={() => payments.changeDirection(true)}
    />
    <span class="fs90 t-6 lh-sm mt-2">Fee Deduction Mode: {feeDeductionModeText}</span>
    <span class="fs80 t-4 lh-1">{$PaymentsInterface.transactionInput.direction === 1 ? 'Amount Entered - Fee = Amount Received' : 'Amount Entered = Amount Received'}</span>
</div>