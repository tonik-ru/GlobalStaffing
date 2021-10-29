<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
    import {Modal, Input, Dropdown, Tabs} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';
    import {Validate} from './../../services/utilities/validate';
    import {getCountries, getStates} from '../../services/misc/getCountriesStates'

    export let open = false;
    export let title = "New Customer";
    export let text = "";

    export let data;

    const dispatch = createEventDispatcher();

    let id = data? data : -1;
    
    let recipient;
    let fullRecipient;
    let countries;
    async function newRecipient() {
		const response = await fetch.POSTJSON("recipientsGet", {id:id, details:1, status:id == -1?0:1})
		fullRecipient = await response.json();
        recipient = fullRecipient.recipients ? fullRecipient.recipients[0] : undefined;
        countries = await getCountries();
	}

    newRecipient();

    let states;
    const getState = async (country) => {
        states = await getStates(country);
    }

    const saveRecipient = async () => {
        let valid = await Validate("newCustomer");
        if (!valid) return false; 
        await fetch.SAVEJSON('recipientSave', recipient).then(res=>{
            if (res.ok) {
                open = false;
                dispatch("save");
            } else {
                alert("Error saving customer");
            }
        });
        
    }
    
    let activeComponent = "Contact";
    
</script>


{#if open && recipient != undefined}
<svelte:component bind:open={open} this={Modal} kind="form" width="900" title={title} text={text} on:close={()=> dispatch("close")} on:submit={()=>saveRecipient()}>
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

    <div id="newCustomer">
        <div class="row w100 {activeComponent == "Contact" ? "" : "dn"}">
            <div class="col-12 col-lg-6">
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
                    <Input bind:value={recipient.phone} label="Phone" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.ein} label="EIN" />
                </div>
            </div>
            <div class="col-12 col-lg-6">
                <div class="mb-3">
                    <Dropdown required search label="Country" bind:selectedValue={recipient.country} placeholder="{_.GetLabel("Choose a country")}" items={countries} on:select={()=>getState(recipient.country)} itemsConstructor="text:name,value:code" />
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
                    <Dropdown required search label="State" items={states} bind:selectedValue={recipient.state} placeholder="Choose a state" itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.zip} required label="Zip" />
                </div>
            </div>
        </div>
    
        <div class="row w100 {activeComponent == "Banking"?"":"dn"}">
            <div class="col-12 col-lg-6">
                <div class="mb-3">
                    <Dropdown label="Wire Type" bind:selectedValue={recipient.bankCompanyType} items={fullRecipient.bankCompanyType} itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Dropdown label="Account Type" bind:selectedValue={recipient.bankAccountType} items={fullRecipient.bankAccountType} itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Dropdown required label="Currency" bind:selectedValue={recipient.bankCurrency} items={fullRecipient.bankCurrency} itemsConstructor="text:Value,value:ID" />
                    
                </div>
                <div class="mb-3">
                    <Dropdown search label="Country" bind:selectedValue={recipient.country} items={countries} placeholder="{_.GetLabel("Choose a country")}" itemsConstructor="text:name,value:code" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.bankFirstName} label="First Name" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.bankLastName} label="Last Name" />
                </div>
            </div>
            <div class="col-12 col-lg-6">
                <div class="mb-3">
                    <Input bind:value={recipient.bankAccountNum} label="Account Number" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.address1} label="Routing Number" />
                </div>
                <div class="mb-3">
                    <Input bind:value={recipient.bankSwiftBic} label="Swift" />
                </div>
            </div>
        </div>
    
        <div class="row w100 {activeComponent == "Accounting"?"":"dn"}">
            <div class="col-12 col-lg-6">
                <div class="mb-3">
                    <Dropdown label="Category" bind:selectedValue={recipient.categoryID} items={fullRecipient.addressCategories} itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Dropdown label="Agreement" bind:selectedValue={recipient.triggerID} items={fullRecipient.aggreementTrigger} itemsConstructor="text:Value,value:ID" />
                </div>
            </div>
            <div class="col-12 col-lg-6">
                <div class="mb-3">
                    <Dropdown label="QBO Vendor" bind:selectedValue={recipient.accountingVendor} items={fullRecipient.accountingVendor} itemsConstructor="text:Value,value:ID" />
                </div>
                <div class="mb-3">
                    <Dropdown label="QBO Category" bind:selectedValue={recipient.accountingCategory} items={fullRecipient.accountingCategory} itemsConstructor="text:Value,value:ID" />
                </div>
            </div>
        </div>
    </div>

</svelte:component>
{/if}