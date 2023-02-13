<!--
  BBA Wallets
  Developer: Nejc Fleimisch Bezlaj
  Example of use:
  
-->
<script lang="ts">
    import { Dropdown } from '../../services/elements';
    import { availableAssets } from '../../services/utilities/stores';
    //import { createEventDispatcher } from 'svelte';

    export let accounts: any = [];
</script>

{#if accounts.length > 0 && $availableAssets}
    <Dropdown
        size="lg"
        search
        {accounts}
        availableAssets={$availableAssets}
        {...$$restProps}
        on:select
    />
{/if}
