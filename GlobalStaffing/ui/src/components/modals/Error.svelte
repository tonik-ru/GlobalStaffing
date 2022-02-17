<script lang="ts">
    import {Modal} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "Error Occurred";
    export let text = "";
    export let data=[];
    export let width=800;

    let systemError = false;
    let securityError = false;
    //let multiSEData = undefined;
    
    if (data && data.length > 0 && data[0].ID) {
        if (data[0].ID == "info") {
            // info error type doesn't show a error box to user, instead it's used by code to handle it uniquely
            open = false;
        } else {
            systemError = true;
        }
    }

    if (!systemError && data["errors"] && data["errors"].length == 1) {
        if (data["errors"][0].Value.length < 80) {
            title = data["errors"][0].Value;
        } else {
            title = "Error Occurred";
            text = data["errors"][0].Value;
        }
    }

    if (data["Message"]) {
        securityError = true;
        title = "Error Occurred";
        text = data["Message"];
    }


    const dispatch = createEventDispatcher();
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} kind="error" text={text} {...$$restProps} {width} on:close={()=> dispatch("close")} on:clickclose={()=> dispatch("clickclose")}>
    {#if systemError}
        <span class="db mb-1 text-wrap text-break fs80 sysError">{data[0]["Value"]}</span>
    {:else if data["errors"] && data["errors"].length > 1}
        {#each data["errors"] as error}
            <span class="db mb-1 text-wrap text-break text-center">{error["Value"]}</span>
        {/each}
    {/if}
</svelte:component>
{/if}

<style>
    .sysError {max-height: 300px; overflow: auto;}
</style>

<svelte:options accessors={true}/>