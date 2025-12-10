<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import Button from '$lib/components/elements/Button.svelte';
	import Context from '$lib/components/elements/Context.svelte';
	import Grid from '$lib/components/elements/DataGrid/Grid.svelte';
	import Device from '$lib/components/helpers/Device.svelte';
	import ModalHandler from '$lib/components/modals/ModalHandler.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { Customers, AddressBookInterface } from './services';
	import { onMount, onDestroy } from 'svelte';
	import MissingData from '../MissingData.svelte';
	import { Dates } from '$lib/services/utilities/dates';
	import EditCustomer from './EditCustomer.svelte';
	import { device } from '$lib/services/utilities/general';

	const core = new Customers();

	let isMounted = false;
	onMount(async () => {
		await load_Customer();
		isMounted = true;
	});

	onDestroy(async () => {
		await core.destroyCustomers();
	});

	let modalDialogOpen = false;
	let passData: iCustomer;

	const load_Customer = async () => {
		isMounted = false;
		await core.loadCustomers();
		isMounted = true;
	};

	const rowActions = (event: UI.mouseEventH, show: boolean) => {
		let target;
		if (event) {
			target = (event.target as Element).querySelector('.opacity0');
		}
		if (target) {
			show ? target.classList.add('opacity1') : target.classList.remove('opacity1');
		}
	};

	const deactive = async (e: iCustomer) => {
		e.status = 1;
		e.active = false;
		await core.editCustomer(e);
		await core.saveProfile();
	};
	const active = async (e: iCustomer) => {
		e.status = 1;
		e.active = true;
		await core.editCustomer(e);
		await core.saveProfile();
	};

	const showDialog = async (e: iCustomer) => {
		e.status = 4;
		modalDialogOpen = true;
		passData = e;
	};

	const viewBlockchain = async (e: iCustomer) => {
		window.open('https://etherscan.io/address/' + e.incomingWallet, '_blank')?.focus();
	};

	const handleMouseEnter = (event: UI.mouseEventH) => rowActions(event, true);

	const handleMouseLeave = (event: UI.mouseEventH) => rowActions(event, false);

	let searchString = '';
	let isSearching = false;
	$: items = Array.isArray($AddressBookInterface?.customers) ? $AddressBookInterface.customers : [];
	$: searchFiltered = [] as any[];
	$: if (searchString && !isSearching) {
		items = searchFiltered;
	} else {
		items = Array.isArray($AddressBookInterface?.customers) ? $AddressBookInterface.customers : [];
	}
</script>

{#if isMounted}
	{#if $AddressBookInterface.states.isLoad && $AddressBookInterface.customers.length}
		<Grid
			search
			searchItems={$AddressBookInterface.customers}
			bind:searchResultItems={searchFiltered}
			bind:searchString
			bind:isSearching
			sortable
			modeMobile="table"
			mobileColumnsIndex="0,6"
			componentClass="tlf fs90"
			className="mb-0"
		>
			<div class="g-h">
				<div class="g-c w30">Name</div>
				<div class="g-c">Recipient</div>
				<div class="g-c">Description</div>
				<div class="g-c">Activity</div>
				<div class="g-c action" />
			</div>

			{#each items as customer}
				<div class="g-r flex-wrap items-center {customer.active ? '' : 'deactive'}" on:mouseenter={handleMouseEnter} on:mouseleave={handleMouseLeave} role="row" tabindex="0">
					<div class="g-c mor3 short flex-1">
						{customer.name}
					</div>
					<div class="g-c mor3 flex-1 text-left">
						<!-- data-tip={$device.desktop ? 'test' : undefined} -->
						{#if customer.recipient}
							<span class="recipientTooltip br-100 b-1 px-2 py-1" data-tip={customer.recipient.name + '\n' + customer.recipient.address1 + ' ' + customer.recipient.city}> Recipient </span>
						{/if}
					</div>
					<div class="g-c mor3 flex-1">
						{customer.description}
					</div>
					<div class="g-c mor3 flex-1">
						{#if customer.lastAmount}
							${customer.lastAmount}
							<br />
							{Dates.DateText(customer.lastTransaction)}
						{/if}
					</div>
					<div class="g-c action">
						<div class="flex justify-end gap-1">
							{#if !customer.locked}
								{#if $device.desktop}
									<div class="opacity0 flex items-center gap-1">
										<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit" onClick={() => core.newCustomer(customer)} />
										<Button icon="clipboard" size="sm" kind="default" data-tip="Clone" onClick={() => core.newCustomer(customer, true)} />
									</div>
								{/if}
								<Context
									items={[
										{ text: 'Edit', onClick: () => core.newCustomer(customer) },
										{ text: 'Clone', onClick: () => core.newCustomer(customer, true) },
										customer.active ? { text: 'Deactive', onClick: () => deactive(customer) } : { text: 'Activate', onClick: () => active(customer) },
										{ text: 'Delete', onClick: () => showDialog(customer), class: 'text-danger' },
										customer.incomingWallet ? { text: 'View Blockchain', onClick: () => viewBlockchain(customer) } : null
									]}
								/>
							{/if}
						</div>
					</div>
				</div>
			{/each}
		</Grid>
	{:else if $AddressBookInterface.states.isLoad && $AddressBookInterface.states.missingData}
		<MissingData title="No Customers" text="Add your first customer." buttonText="Add Customers" onClick={() => core.newCustomer()} />
	{:else}
		<div class="page_main container mb-5">
			<ActivityLoader />
		</div>
	{/if}
{:else}
	<ActivityLoader />
{/if}

{#if $AddressBookInterface.newCustomer.modalOpen}
	<EditCustomer
		bind:open={$AddressBookInterface.newCustomer.modalOpen}
		bind:title={$AddressBookInterface.newCustomer.title}
		data={$AddressBookInterface.newCustomer.customerData}
		on:close={() => core.clearNewCustomerData()}
		on:save={load_Customer}
	/>
{/if}

{#if modalDialogOpen}
	<ModalHandler
		type="empty"
		singleAction={false}
		bind:open={modalDialogOpen}
		title={'Are you sure you want to remove customer?'}
		actionText={'Remove'}
		actionKind="danger"
		contentClass="text-center pb0"
		titleClass="justify-center"
		text={typeof passData !== 'number' && passData ? passData.name : ''}
		on:submit={() => {
			if (typeof passData !== 'number' && passData) core.removeCustomer(passData);
		}}
		on:close={() => core.clearNewCustomerData()}
	/>
{/if}

<style>
	.deactive {
		color: #ababab;
	}

	@media (min-width: 1201px) {
		:global(.short) {
			max-width: 150px;
			word-break: break-all;
			width: 100%;
		}
	}
	@media (min-width: 992px) and (max-width: 1200px) {
		:global(.isTable .g-r .g-c) {
			word-break: break-all;
		}
		:global(.short) {
			max-width: 151px;
		}
	}
</style>
