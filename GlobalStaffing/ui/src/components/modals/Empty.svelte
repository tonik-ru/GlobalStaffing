<script lang="ts">
    import {Modal} from '../../services/elements'
    import _ from '../../services/utilities/languages'
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "";
    export let text = "";

    const dispatch = createEventDispatcher();
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} kind="noaction" text={text} {...$$restProps} on:close={()=> dispatch("close")} on:clickclose={()=> dispatch("clickclose")}>
    <slot/>
</svelte:component>
{/if}