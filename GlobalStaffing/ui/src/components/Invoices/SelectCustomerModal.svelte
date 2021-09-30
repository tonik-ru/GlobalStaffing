<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
    import {Modal, Ticket, Button} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "Link Recipient to Company";
    export let text = "Here is a list of public companies we found based on your selected recipient's name and postal code. Please select for the list or add a new one.";

    export let data;
    
    let selectedCompany="";

    const dispatch = createEventDispatcher();

    const newRecipient = () => {
        dispatch("newRecipient");
    }

    let ticketValue=""
    const handleTicket = (event) => {
        ticketValue = event.detail.selectedValue;
    }

    const saveRecipient = async () => {
        let recipient = data.recipient;
        recipient["status"] = 3;
        recipient["linkedCustomerID"] = ticketValue;
        console.log(recipient);
        await fetch.POSTJSON('/api/Site/recipientSave', recipient).then(res=>{
            if (res.ok) {
                open = false;
            } else {
                alert("Error saving customer");
            }
        });
        
    }
    

    console.log(data);
    
    //selectedCompany = company["id"]
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} width="850" kind="form" text={text} on:close={()=> dispatch("close")} on:submit={()=>saveRecipient()}>
    <div class="d-flex w100 i-vc mb-3">
        <label for="" class="form-label mb0 flex-1">List of Public Companies</label>
        <Button kind="primary" icon="plus" text="Add New" size="md" onClick={()=> newRecipient()} />
    </div>
    <div class="row">
        {#each data.companies as company}
            <div class="{data.companies.length > 1? "col-12 col-md-6" : "col-12"}">
                <Ticket title={company["company"]} className="mb-3" value={company["id"]} selectable group="a1" on:select={handleTicket}>
                    <span class="db">{company["address1"]}</span>
                    <span class="db">{company["city"]}</span>
                    <span class="db">{company["zip"]}, {company["state"]}, {company["country"]}</span>
                </Ticket>
            </div>
        {/each}
    </div>
</svelte:component>
{/if}