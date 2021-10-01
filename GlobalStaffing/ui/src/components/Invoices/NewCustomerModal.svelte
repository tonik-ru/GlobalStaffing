<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
    import {Modal, Button, Input, Dropdown} from '../../services/elements';
    import { createEventDispatcher, onDestroy } from 'svelte';

    export let open = false;
    export let title = "New Customer";
    export let text = "";

    export let data;

    const dispatch = createEventDispatcher();

    let id = data? data : -1;
    let recipient;
    let fullRecipient;
    async function newRecipient() {
		const response = await fetch.POST("recipientsGet", {id:id, details:1, status:id == -1?0:1})
		fullRecipient = await response.json();
        recipient = fullRecipient.recipients ? fullRecipient.recipients[0] : undefined;
        console.log(fullRecipient);
        console.log(recipient);
        
	}

    newRecipient();
</script>


{#if open && recipient != undefined}
<svelte:component bind:open={open} this={Modal} kind="form" width="900" title={title} text={text} on:close={()=> dispatch("close")}>
        <div class="row w100">
            <div class="col-6">
                <div class="mb-3">
                    <Input bind:value={recipient.name} required label="Name" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.emailAddress} type="email" required label="Email Address" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.company} required label="Company or Full Name" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.phone} required label="Phone" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.ein} label="EIN" />
                </div>
            </div>
            <div class="col-6">
                <div class="mb-3">
                    <Dropdown required label="Country" bind:selectedValue={recipient.country} items={fullRecipient.countryList} itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.address1} required label="Address 1" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.address2} label="Address 2" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.city} required label="City" />
                </div>
                <div class="mb-3">
                    <Dropdown required label="State" items={recipient.state} />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.zip} required label="Zip" />
                </div>
            </div>
        </div>
</svelte:component>
{/if}