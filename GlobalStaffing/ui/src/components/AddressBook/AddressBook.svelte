<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, Context, DataGrid, Label, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown } from './../../services/elements';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import PageTitle from './../PageTitle.svelte';
	import { device } from '../../services/utilities/general';
	import { AddressBook, AddressBookInterface } from './services';
	import { onMount } from 'svelte';
	import MissingData from '../MissingData.svelte';
	import NewCustomerModal from '../Invoices/NewCustomerModal.svelte';

	const core = new AddressBook();

	onMount(async () => {
		await core.loadRecipients();
	});

	let activeComponent = 'Recipients';
	let modalOpen = false;
	let modalDialogOpen = false;
	let passData;
	let isClone = false;

	const rowActions = (event, show) => {
		let target;
		if (event) {
			target = event.target.querySelector('.opacity0');
		}
		if (target) {
			show ? target.classList.add('opacity1') : target.classList.remove('opacity1');
		}
	};

	const addRecipients = (e = -1) => {
		console.log(e);
		passData = e;
		modalOpen = true;
		isClone = false;
	};

	const clone = (e) => {
		isClone = true;
		passData = e;
		modalOpen = true;
	};

	const handleClose = async () => {
		await core.loadRecipients();
		passData = -1;
		modalOpen = false;
		isClone = false;
	};
	const showDialog = async (e) => {
		modalDialogOpen = true;
		passData = e;
	};
</script>

<PageTitle type={'all'} title={activeComponent}>
	<svelte:fragment slot="button">
		<Button text="Add Recipient" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => addRecipients()} />
	</svelte:fragment>
	<svelte:fragment slot="tabs">
		<Tabs
			full={false}
			tabs={[
				{ title: 'Recipients', name: 'Recipients' },
				{ title: 'Customers', name: 'Customers', url: '/Profile/Income' },
			]}
			bind:activeComponent />
	</svelte:fragment>
</PageTitle>
{#if $AddressBookInterface.states.isLoad && $AddressBookInterface.data && $AddressBookInterface.data.length > 0}
	{#if activeComponent == 'Recipients'}
		<div class="container page_main mb-5">
			<div class="mb-4 dt w100">
				<DataGrid search sortable mobileFlex={false} mobileColumnsIndex="0,6">
					<div class="g-h">
						<div class="g-c">Name</div>
						<div class="g-c">Company</div>
						<div class="g-c">Country</div>
						<div class="g-c">Address</div>
						<div class="g-c">Vendor</div>
						<div class="g-c">Category</div>
						<div class="g-c action" />
					</div>

					{#each $AddressBookInterface.data as recipient}
						<div class="g-r flex-wrap" on:mouseenter={(event) => rowActions(event, true)} on:mouseleave={(event) => rowActions(event, false)}>
							<div class="g-c mor3 flex-1">
								{recipient.name}
							</div>
							<div class="g-c mor3 flex-1">
								{recipient.company}
							</div>
							<div class="g-c mor3 flex-1">
								{recipient.country}
							</div>
							<div class="g-c mor3 flex-1">
								{recipient.address1}
								{recipient.city}
								{recipient.state}
								{recipient.zip}
							</div>
							<div class="g-c mor3 flex-1">
								{recipient.accountingVendor}
							</div>
							<div class="g-c mor3 flex-1">
								{recipient.accountingCategory}
							</div>
							<div class="g-c action">
								<div class="d-flex gap-1 justify-content-end">
									<Device type="desktop">
										<div class="d-flex gap-1 opacity0 align-items-center">
											<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit" onClick={() => addRecipients(recipient.id)} />
											<Button icon="clipboard" size="sm" kind="default" data-tip="Clone" onClick={() => clone(recipient.id)} />
										</div>
									</Device>
									<Context
										items={[
											{ text: 'Edit', onClick: () => addRecipients(recipient.id) },
											{ text: 'Clone', onClick: () => clone(recipient.id) },
											{ text: 'Delete', onClick: () => showDialog(recipient), class: 'text-danger' },
										]} />
								</div>
							</div>
						</div>
					{/each}
				</DataGrid>
			</div>
		</div>
	{/if}
{:else if $AddressBookInterface.states.isLoad && $AddressBookInterface.states.missingData}
	<MissingData title="No Recipients" text="Add your first recipient." buttonText="Add Recipients" onClick={() => addRecipients()} />
{:else}
	<ActivityLoader />
{/if}

{#if modalOpen}
	<NewCustomerModal open={true} title={'Add Recipient'} data={passData} on:close={() => handleClose()} {isClone} />
{/if}

{#if modalDialogOpen}
	<ModalHandler
		type="empty"
		singleAction={false}
		bind:open={modalDialogOpen}
		title={'Are you sure you want to remove account?'}
		actionText={'Remove'}
		actionKind="danger"
		contentClass="text-center pb0"
		titleClass="justify-content-center"
		text={passData.name}
		on:submit={() => core.removeRecipient(passData.id)}
		on:close={() => handleClose()} />
{/if}
