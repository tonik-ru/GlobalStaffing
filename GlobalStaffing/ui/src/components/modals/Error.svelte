<script lang="ts">
    import {Modal} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "Error Occurred";
    export let text = "";
    export let data=[];

    let systemError = false;
    if (data && data.length > 0 && data[0].ID && data[0].ID == "abort" ) {
        systemError = true;
    }


    const dispatch = createEventDispatcher();
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} kind="danger" text={text} on:close={()=> dispatch("close")}>
    {#each data["errors"] as error}
        <span class="db mb-1 text-wrap text-break {systemError?"fs80 sysError":""}">{error["Value"]}</span>
    {/each}
</svelte:component>
{/if}

<style>
    .sysError {max-height: 300px; overflow: auto;}
</style>