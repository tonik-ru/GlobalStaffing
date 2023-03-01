<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, Context, DataGrid, Tip, Label, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown } from './../../services/elements';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import PageTitle from './../PageTitle.svelte';
	import { device } from '../../services/utilities/general';
	import { AddressBook, Customers, AddressBookInterface } from './services';
	import { onMount, onDestroy } from 'svelte';
	import MissingData from '../MissingData.svelte';
	import NewCustomerModal from '../Invoices/NewCustomerModal.svelte';
	import { Dates } from '../../services/utilities/dates';
	import EditCustomer from './EditCustomer.svelte';
	const core = new Customers();

	onMount(async () => {
		await core.loadCustomers();
	});

	onDestroy(async () => {
		await core.destroyCustomers();
	});

	let activeComponent = 'Customers';
	let modalOpen = false;
	let modalDialogOpen = false;
	let passData: iProfileViewFull | iAddress | number;
	let isClone = false;
	let title = 'New Customer';

	const rowActions = (event: tMouseEvent, show: boolean) => {
		let target;
		if (event) {
			target = (event.target as Element).querySelector('.opacity0');
		}
		if (target) {
			show ? target.classList.add('opacity1') : target.classList.remove('opacity1');
		}
	};

	const addRecipients = (e: number | iProfileViewFull | iAddress = 0) => {
		if (e == 0) {
			title = 'New Customer';
			if(typeof passData !== 'number' && isRecipientIProfileViewFull(passData)) passData.addressID = -1;
		} else {
			title = 'Edit Customer';
			if (typeof e !== 'number' && isRecipientIProfileViewFull(e)) core.editCustomer(e);
			passData = e;
		}

		modalOpen = true;
		isClone = false;
	};

	const clone = (e: iProfileViewFull | iAddress) => {
		if (isRecipientIProfileViewFull(e)) {
			e.id = -1;
			e.isClone = true;
			e.status = 2;
			core.editCustomer(e);
			passData = e;
			title = 'New Customer';
			modalOpen = true;
		}
	};

	const deactive = async (e: iProfileViewFull | iAddress) => {
		if (isRecipientIProfileViewFull(e)) {
			e.status = 1;
			e.active = false;
			await core.editCustomer(e);
			await core.saveProfile();
		}
	};
	const active = async (e: iProfileViewFull | iAddress) => {
		if (isRecipientIProfileViewFull(e)) {
			e.status = 1;
			e.active = true;
			await core.editCustomer(e);
			await core.saveProfile();
		}
	};

	const handleClose = async () => {
		// await core.loadCustomers();
		passData = -1;
		modalOpen = false;
		isClone = false;
	};
	const showDialog = async (e: iProfileViewFull | iAddress) => {
		e.status = 4;
		modalDialogOpen = true;
		passData = e;
	};

	const viewBlockchain = async (e: iProfileViewFull | iAddress) => {
		if (isRecipientIProfileViewFull(e)) window.open('https://etherscan.io/address/' + e.incomingWallet, '_blank')?.focus();
	};

	const handleMouseEnter = (event: tMouseEvent) => rowActions(event, true);

	const handleMouseLeave = (event: tMouseEvent) => rowActions(event, false);

	const isRecipientIProfileViewFull = (customer: iProfileViewFull | iAddress): customer is iProfileViewFull => {
		return 'recipient' in customer;
	}
</script>

{#if $AddressBookInterface.states.isLoad && $AddressBookInterface.data && $AddressBookInterface.data.length > 0}
	{#if activeComponent == 'Customers'}
		<div class="container page_main">
			<div class="dt w100">
				<DataGrid search sortable mobileFlex={false} mobileColumnsIndex="0,6" componentClass="tlf fs90" className="mb-0">
					<div class="g-h">
						<div class="g-c w30">Name</div>
						<div class="g-c">Recipient</div>
						<div class="g-c">Description</div>
						<div class="g-c">Activity</div>
						<div class="g-c action" />
					</div>

					{#each $AddressBookInterface.data as customer}
						{#if isRecipientIProfileViewFull(customer)}
							<div class="g-r ai-c flex-wrap {customer.active ? '' : 'deactive'}" on:mouseenter={handleMouseEnter} on:mouseleave={handleMouseLeave}>
								<div class="g-c mor3 flex-1 short">
									{customer.name}
								</div>
								<div class="g-c mor3 flex-1 text-start">
									<!-- data-tip={$device.desktop ? 'test' : undefined} -->
									{#if customer.recipient}
										<span class="recipientTooltip px-2 py-1 br-100 b-1" data-tip={customer.recipient.name + '\n' + customer.recipient.address1 + ' ' + customer.recipient.city}>
											Recipient
										</span>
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
									<div class="d-flex gap-1 jc-e">
										{#if !customer.locked}
											<Device type="desktop">
												<div class="d-flex gap-1 opacity0 ai-c">
													<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit" onClick={() => addRecipients(customer)} />
													<Button icon="clipboard" size="sm" kind="default" data-tip="Clone" onClick={() => clone(customer)} />
												</div>
											</Device>
											<Context
												items={[
													{ text: 'Edit', onClick: () => addRecipients(customer) },
													{ text: 'Clone', onClick: () => clone(customer) },
													customer.active ? { text: 'Deactive', onClick: () => deactive(customer) } : { text: 'Activate', onClick: () => active(customer) },
													{ text: 'Delete', onClick: () => showDialog(customer), class: 'text-danger' },
													customer.incomingWallet ? { text: 'View Blockchain', onClick: () => viewBlockchain(customer) } : null,
												]}
											/>
										{/if}
									</div>
								</div>
							</div>
						{/if}
					{/each}
				</DataGrid>
			</div>
		</div>
	{/if}
{:else if $AddressBookInterface.states.isLoad && $AddressBookInterface.states.missingData}
	<MissingData title="No Recipients" text="Add your first recipient." buttonText="Add Recipients" onClick={() => addRecipients()} />
{:else}
	<div class="container page_main mb-5">
		<ActivityLoader />
	</div>
{/if}

{#if modalOpen}
	<EditCustomer open={true} {title} data={passData} on:close={() => handleClose()} />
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
		titleClass="jc-c"
		text={typeof passData !== 'number' && isRecipientIProfileViewFull(passData) ? passData.name : ''}
		on:submit={() => {
			if (typeof passData !== 'number' && isRecipientIProfileViewFull(passData)) core.removeCustomer(passData)
		}}
		on:close={() => handleClose()}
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
