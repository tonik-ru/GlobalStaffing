<script lang="ts">
    import type { PageData } from './$types';
    import ToggleButton from '$elements/ToggleButton.svelte';
    import { PaymentsInterface } from '$lib/components/Payments2/services';
	import Amount from '$components/Payments2/Amount.svelte';

    export let data: PageData;

    $: feeDeductionModeText = $PaymentsInterface.ui.wizardStepsBar.transfer[$PaymentsInterface.transaction.direction - 1]?.text || '';
</script>


<ToggleButton
    nav
    className="AlignCenter"
    iconPosition="left"
    iconSize={18}
    disabled={!$PaymentsInterface.ui.settings.enableModifyDirection}
    items={$PaymentsInterface.ui.wizardStepsBar.transfer}
    bind:selectedValue={$PaymentsInterface.transaction.direction}
    on:select={() => $PaymentsInterface.changeDirection(true)}
/>
<div class="d-flex flex-column gap-1 mx-auto ai-c">
    <span class="fs90 t-6 lh-sm mt-2">Fee Deduction Mode: {feeDeductionModeText}</span>
    <span class="fs80 t-4 lh-1">{$PaymentsInterface.transaction.direction === 1 ? 'Amount Entered - Fee = Amount Received' : 'Amount Entered = Amount Received'}</span>

</div>

<Amount />
