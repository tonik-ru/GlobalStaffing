<script lang="ts">
    import type { PageData } from './$types';
    import { onMount } from 'svelte';
    import ToggleButton from '$elements/ToggleButton.svelte';
    import { PaymentsInterface, PaymentsPageInit } from '$lib/components/Payments2/services';
    import { route } from '$services/utilities/stores';

    import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
    import Estimates from '$components/Payments2/Estimates.svelte';
    import AuthCheck from '$lib/components/modals/AuthCheck.svelte';

    export let data: PageData;

    let isMounted = false;
    onMount(async () => {
        await PaymentsPageInit(String($route.page));
        isMounted = true;
    });

</script>

{#if isMounted}
    <Estimates />
{:else}
    <ActivityLoader height="220" />
{/if}

{#if $PaymentsInterface.ui.authOpen}
    <AuthCheck bind:open={$PaymentsInterface.ui.authOpen} bind:data={$PaymentsInterface.transaction.authentication} on:submit={async () => await $PaymentsInterface.createTransaction(true)} />
{/if}