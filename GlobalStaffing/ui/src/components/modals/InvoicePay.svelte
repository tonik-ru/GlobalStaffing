<script lang="ts">
    import {Modal} from '../../services/elements'
    import _ from '../../services/utilities/languages'
    import {Dropdown, ToggleGroup, Toggle} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "Pay Invoice";
    export let text = "";
    export let data = [];

    console.log(data);

    if (data) {
        title = "Pay Invoice #" + data["invoice"]["id"];
    }

    const dispatch = createEventDispatcher();
</script>


{#if open}
<svelte:component
    bind:open={open}
    text={text}
    this={Modal}
    title={title}
    icon="/app/bill-animated"
    iconSize="xl"
    kind="full"
    actionText="Invoice Paid"
    on:close={()=> dispatch("close")}
    >
    
    <ToggleGroup label="Preffered Network" required group="payNetwork" className="mb-3">
        <Toggle text="BNB" kind="pill" size="sm"/>
        <Toggle text="BSC" kind="pill" size="sm"/>
        <Toggle text="BTC" kind="pill" size="sm"/>
        <Toggle text="ETH" kind="pill" size="sm"/>
        <Toggle text="SOL" kind="pill" size="sm"/>
        <Toggle text="TRX" kind="pill" size="sm"/>
    </ToggleGroup>

    <Dropdown label="Paying Asset" required placeholder="Select Asset..." className="mb-3" items={data["payment"]} itemsConstructor="text:coinCode,value:coinCode"/>

    <span class="db fs90 text-center">After transferring, please click on <b>"Invoice Paid"</b> button to close the invoice.</span>
</svelte:component>
{/if}