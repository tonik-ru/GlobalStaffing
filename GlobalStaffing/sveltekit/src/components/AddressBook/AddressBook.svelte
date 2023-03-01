<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, Tabs } from './../../services/elements';
	import PageTitle from './../PageTitle.svelte';
	import { AddressBook, Customers as CustomersClass } from './services';
	import NewCustomerModal from '../Invoices/NewCustomerModal.svelte';
	import EditCustomer from './EditCustomer.svelte';
	import CustomersTab from './CustomersTab.svelte';
	import RecipientsTab from './RecipientsTab.svelte';

	const core = new AddressBook();
	const coreCustomers = new CustomersClass();

	let activeComponent = 'Recipients';
	let modalOpen = false;
	let passData: number | {addressID: number};
	let isClone = false;
	let title = 'New Customer';

	const addRecipients = (e = -1) => {
		passData = e;
		modalOpen = true;
		isClone = false;
	};

	const handleClose = async () => {
		if (activeComponent == 'Recipients') {
			await core.loadRecipients();
		}
		passData = -1;
		modalOpen = false;
		isClone = false;
	};

	/* Customers */

	const addCustomer = (e = 0) => {
		if (e == 0) {
			// passData = [];
			title = 'New Customer';
			let tempPassData: {addressID: number} = {
				addressID: 0
			};
			tempPassData.addressID = -1;

			passData = tempPassData;
		} else {
			title = 'Edit Customer';
			if (typeof e !== 'number') coreCustomers.editCustomer(e);
			passData = e;
		}
		modalOpen = true;
		isClone = false;
	};
</script>

<div class="bg-white shadow-ticket msn">
	<PageTitle type={'all'} title={activeComponent}>
		<svelte:fragment slot="button">
			{#if activeComponent == 'Recipients'}
				<Button text="Add Recipient" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => addRecipients()} />
			{:else}
				<Button text="Add Customer" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => addCustomer()} />
			{/if}
		</svelte:fragment>
		<svelte:fragment slot="tabs">
			<Tabs
				full={false}
				tabs={[
					{ title: 'Recipients', name: 'Recipients' },
					{ title: 'Customers', name: 'Customers' },
				]}
				bind:activeComponent
			/>
		</svelte:fragment>
	</PageTitle>

	<div class="p-4 pt-0">
		{#if activeComponent == 'Recipients'}
			<RecipientsTab />
			{#if modalOpen}
				<NewCustomerModal open={true} title={'Add Recipient'} data={passData} on:close={() => handleClose()} {isClone} />
			{/if}
		{:else}
			<CustomersTab />
			{#if modalOpen}
				<EditCustomer open={true} {title} data={passData} on:close={() => handleClose()} />
			{/if}
		{/if}
	</div>
</div>
