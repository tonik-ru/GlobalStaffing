<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
    import {Modal, Ticket} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "Link Recipient to Company";
    export let text = "Here is a list of public companies we found based on your selected recipient's name and postal code. Please select for the list or add a new one.";

    export let data;

    const dispatch = createEventDispatcher();

    // data = data + data;
    console.log(data);
    
    
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} width="750" kind="form" singleAction="true" actionText="{_.GetLabel("close")}" text={text} on:close={()=> dispatch("close")}>
    <div class="row w100">
        {#each data as recipient}
            <div class="{data.length > 1? "col-6" : "col-12"}">
                <Ticket title={recipient["company"]} className="mb-3">
                    <span class="db">{recipient["address1"]}</span>
                    <span class="db">{recipient["city"]}</span>
                    <span class="db">{recipient["zip"]} {recipient["state"]} {recipient["country"]}</span>
                </Ticket>
            </div>
        {/each}
    </div>
</svelte:component>
{/if}