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
	import { FormatString } from '$services/utilities/format';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
    import Note from '$elements/Note.svelte';
    import Label from '$elements/Label.svelte';

    export let data: PageData;

    let isMounted = false;
    onMount(async () => {
        await PaymentsPageInit(String($route.page));
        isMounted = true;
    });

    $: feeDeductionModeText = $PaymentsInterface.ui.wizardStepsBar.transfer[$PaymentsInterface.transaction.direction - 1]?.text || '';

    $:console.log($PaymentsInterface.estimate)
</script>

<div class="d-flex flex-column gap-2 w100 ai-c my-2">
    <h6 class=" t-6 lh-sm m-0 p-0">Transfer Details</h6>
</div>


<!-- <Estimates /> -->

<style>
    .separator-line {
        width: 2px;
        height: 100%;
        background:linear-gradient(to bottom, #ffffff00, #b6b6b65d, rgba(224, 224, 224, 0));
        margin: 0 2px;
    }

    .quickEstimatesCol {min-width: 80px;}
</style>