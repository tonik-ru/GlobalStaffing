<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
    import {Modal, Button, Input, Dropdown} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "New Customer";
    export let text = "";

    const dispatch = createEventDispatcher();

    let data;
    let recipient;
    async function newRecipient() {
		const response = await fetch.POST("/api/Site/recipientsGet", {id:-1, details:1})
		data = await response.json();
        recipient = data.recipients ? data.recipients[0] : undefined;
		console.log(data);
	}

    newRecipient();
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} kind="form" width="900" title={title} text={text} on:close={()=> dispatch("close")}>
    {#if recipient != undefined}
        <div class="row w100">
            <div class="col-6">
                <div class="mb-3">
                    <Input bind:value={recipient.accountingCategory} required label="Name" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.accountingCategory} type="email" required label="Email Address" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.accountingCategory} required label="Company or Full Name" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.accountingCategory} required label="Phone" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.accountingCategory} label="EIN" />
                </div>
            </div>
            <div class="col-6">
                <div class="mb-3">
                    <Dropdown required label="Country" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.accountingCategory} required label="Address 1" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.accountingCategory} label="Address 2" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.accountingCategory} required label="City" />
                </div>
                <div class="mb-3">
                    <Dropdown required label="State" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.accountingCategory} required label="Zip" />
                </div>
            </div>
        </div>
    {/if}
</svelte:component>
{/if}