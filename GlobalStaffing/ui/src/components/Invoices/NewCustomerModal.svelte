<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
    import {Modal, Button, Input, Dropdown, Tabs} from '../../services/elements';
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
    
    let activeComponent = "Contact";
    
</script>


{#if open && recipient != undefined}
<svelte:component bind:open={open} this={Modal} kind="form" width="900" title={title} text={text} on:close={()=> dispatch("close")}>
    <Tabs 
        full
        className="mb-4"
        tabs={[
            {component: 'Contact', name: 'Contact'}, 
            {component: 'Banking', name: 'Banking'},
            {component: 'Accounting', name: 'Accounting'}
        ]}
        bind:activeComponent
    />

    {#if activeComponent == "Contact"}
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
    {/if}

    {#if activeComponent == "Banking"}
        <div class="row w100">
            <div class="col-6">
                <div class="mb-3">
                    <Dropdown required label="Wire Type" bind:selectedValue={recipient.bankCompanyType} items={fullRecipient.bankCompanyType} itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Dropdown required label="Account Type" bind:selectedValue={recipient.bankAccountType} items={fullRecipient.bankAccountType} itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Dropdown required label="Currency" bind:selectedValue={recipient.bankCurrency} items={fullRecipient.bankCurrency} itemsConstructor="text:Value,value:ID" />
                    
                </div>
                <div class="mb-3">
                    <Dropdown required label="Country" bind:selectedValue={recipient.country} items={fullRecipient.countryList} itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.bankFirstName} label="First Name" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.bankLastName} label="Last Name" />
                </div>
            </div>
            <div class="col-6">
                <div class="mb-3">
                    <Input bind:value={recipient.bankAccountNum} required label="Account Number" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.address1} required label="Routing Number" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.bankSwiftBic} label="Swift" />
                </div>
            </div>
        </div>
    {/if}

    {#if activeComponent == "Accounting"}
        <div class="row w100">
            <div class="col-6">
                <div class="mb-3">
                    <Dropdown required label="Category" bind:selectedValue={recipient.accountingCategory} items={fullRecipient.addressCategories} itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Dropdown required label="Agreement" bind:selectedValue={recipient.triggerID} items={fullRecipient.aggreementTrigger} itemsConstructor="text:Value,value:ID" />
                </div>
            </div>
            <div class="col-6">
                <div class="mb-3">
                    <Dropdown required label="QBO Vendor" bind:selectedValue={recipient.accountingVendor} items={fullRecipient.accountingVendor} itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Dropdown required label="QBO Category" bind:selectedValue={recipient.bankAccountType} items={fullRecipient.bankAccountType} itemsConstructor="text:Value,value:ID" />
                </div>
            </div>
        </div>
    {/if}

</svelte:component>
{/if}