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

    export let data: PageData;

    let isMounted = false;
    onMount(async () => {
        await PaymentsPageInit(String($route.page));
        isMounted = true;
    });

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
<div class="d-flex flex-column gap-1 mx-auto ai-c mb-2">
    <span class="fs90 t-6 lh-sm mt-2">Fee Deduction Mode: {feeDeductionModeText}</span>
    <span class="fs80 t-4 lh-1">{$PaymentsInterface.transaction.direction === 1 ? 'Amount Entered - Fee = Amount Received' : 'Amount Entered = Amount Received'}</span>

</div>

{#if isMounted}
    <Amount />

    {#if $PaymentsInterface.estimate}
        <RouteSettings />
    {/if}
{:else}
    <ActivityLoader height="170" />
{/if}
<!-- <Estimates /> -->