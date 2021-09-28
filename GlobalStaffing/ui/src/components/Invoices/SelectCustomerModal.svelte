<script lang="ts">
    import {Modal} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "";
    export let text = "";

    const dispatch = createEventDispatcher();
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} kind="danger" text={text} on:close={()=> dispatch("close")}/>
{/if}