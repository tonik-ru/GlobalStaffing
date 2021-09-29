<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
    import {Modal, Ticket, Button} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "Link Recipient to Company";
    export let text = "Here is a list of public companies we found based on your selected recipient's name and postal code. Please select for the list or add a new one.";

    export let data;
    
    let selectedCompany;

    const dispatch = createEventDispatcher();

    const newRecipient = () => {
        dispatch("newRecipient");
    }

    console.log(data);
    
    
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} width="750" kind="form" text={text} on:close={()=> dispatch("close")}>
    <div class="d-flex w100 i-vc mb-3">
        <label for="" class="form-label mb0 flex-1">List of Public Companies</label>
        <Button kind="primary" icon="plus" text="Add New" size="md" onClick={()=> newRecipient()} />
    </div>
    <div class="row">
        {#each data as recipient}
            <div class="{data.length > 1? "col-12 col-md-6" : "col-12"}">
                <Ticket title={recipient["company"]} className="mb-3" onClick={selectedCompany = recipient["id"]}>
                    <span class="db">{recipient["address1"]}</span>
                    <span class="db">{recipient["city"]}</span>
                    <span class="db">{recipient["zip"]} {recipient["state"]} {recipient["country"]}</span>
                </Ticket>
            </div>
        {/each}
    </div>
</svelte:component>
{/if}