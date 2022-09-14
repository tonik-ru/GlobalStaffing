<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import { Button, Tabs } from '../../../services/elements';
	import { AddressBook, Customers as CustomersClass } from '../../../components/AddressBook/services';
	import NewCustomerModal from '../../../components/Invoices/NewCustomerModal.svelte';
	import EditCustomer from '../../../components/AddressBook/EditCustomer.svelte';
	import CustomersTab from '../../../components/AddressBook/CustomersTab.svelte';
	import RecipientsTab from '../../../components/AddressBook/RecipientsTab.svelte';
    import { url,goto, isActive, meta, activeRoute  } from '@roxi/routify';
    import { onMount, onDestroy } from 'svelte';

	const core = new AddressBook();
	const coreCustomers = new CustomersClass();

    
    export let context
    const {node} = context

	let activeComponent = 'Recipients';
	let modalOpen = false;
	let passData;
	let isClone = false;
	let pageTitle = "";
    let title = "";

	const addRecipients = (e = -1) => {
		passData = e;
		modalOpen = true;
		isClone = false;
	};

	const handleClose = async () => {
 		if (pageTitle == 'Recipients') {
			await core.loadRecipients();
		}else{
            await coreCustomers.loadCustomers();
        }
		passData = -1;
		modalOpen = false;
		isClone = false;
	};

	/* Customers */

	const addCustomer = (e = 0) => {
		if (e == 0) {
			passData = [];
			title = 'New Customer';
			passData.addressID = -1;
		} else {
			title = 'Edit Customer';
			coreCustomers.editCustomer(e);
			passData = e;
		}
		modalOpen = true;
		isClone = false;
	};

    let isMounted = false;
    let activePath;
	onMount(async () => {
		activePath = $activeRoute.leaf.node.name;
		isMounted = true;
	});

    const handleTabNav = () => {
        $goto(activePath)
    }


</script>
{#if isMounted}
<div class="bg-white shadow-ticket msn">
    <div class="bg-white shadow-ticket msn">
        <div class="row p-4">
            <div class="d-flex justify-content-between">
                <div>
                    <h4 class="">{pageTitle}</h4>
                </div>
                <div>
                    {#if pageTitle == 'Recipients'}
                        <Button text="Add Recipient" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => addRecipients()} />
                    {:else}
                        <Button text="Add Customer" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => addCustomer()} />
                    {/if}
                </div>
            </div>
        </div>
        <Tabs
				full={false}
				tabs={[
					{ title: 'Recipients', path:"./recipient", pageTitle:"Recipients"},
					{ title: 'Customers',  path:"./customers", pageTitle:"Customers" },
				]}
				bind:title={pageTitle}
                bind:activePath
                on:select={handleTabNav} />
    </div>
    <div class="px-4 pb-4">
		<slot options={{noScroll: true}} />
	</div>
</div>
    {#if modalOpen && pageTitle == 'Recipients'}
        <NewCustomerModal open={true} title={'Add Recipient'} data={passData} on:close={() => handleClose()} {isClone} />
    {/if}
    {#if modalOpen && pageTitle == 'Customers'}
        <EditCustomer open={true} {title} data={passData} on:close={() => handleClose()} />
    {/if}  
{/if}



