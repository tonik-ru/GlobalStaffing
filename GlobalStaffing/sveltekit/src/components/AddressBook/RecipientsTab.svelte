<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, Context, DataGrid, Device, ModalHandler } from './../../services/elements';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { AddressBook, AddressBookInterface } from './services';
	import { onMount, onDestroy } from 'svelte';
	import MissingData from '../MissingData.svelte';
	import NewCustomerModal from '../Invoices/NewCustomerModal.svelte';
	import { device } from '../../services/utilities/general';

	const core = new AddressBook();

	let activeComponent = 'Recipients';
	let modalOpen = false;
	let modalDialogOpen = false;
	let passData: iProfileViewFull | iAddress | number;
	let isClone = false;

	onMount(async () => {
		await core.loadRecipients();
	});

	onDestroy(async () => {
		await core.destroyRecipients();
	});

	const rowActions = (event: tMouseEventH, show: boolean) => {
		let target;
		if (event) {
			target = (event.target as Element).querySelector('.opacity0');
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

	const clone = (e: number) => {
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
	const showDialog = async (e: iProfileViewFull | iAddress) => {
		modalDialogOpen = true;
		passData = e;
	};

	const handleMouseEnter = (event: tMouseEventH) => rowActions(event, true);

	const handleMouseLeave = (event: tMouseEventH) => rowActions(event, false);

	const isRecipientIAddress = (recipient: iProfileViewFull | iAddress): recipient is iAddress => {
		return 'accountingCategory' in recipient;
	};
</script>

{#if $AddressBookInterface.states.isLoad && $AddressBookInterface.data && $AddressBookInterface.data.length > 0}
	{#if activeComponent == 'Recipients'}
		<div class="bg-white shadow-ticket msn">
			<div class="row p-4">
				<div class="d-flex jc-between ai-c mb-3">
					<div>
						<h4 class="">Recipients</h4>
					</div>
					<div>
						<Button text="Add New" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => addRecipients()} />
					</div>
				</div>
			</div>
			<div class="pb-4" class:px-4={$device.desktop}>
				<div class="container page_main">
					<div class="dt w100">
						<DataGrid search sortable mobileFlex={false} mobileColumnsIndex="0,6" className="mb-0" componentClass="tlf fs90">
							<div class="g-h">
								<div class="g-c w30">Name</div>
								<div class="g-c w20">Company</div>
								<!-- <div class="g-c">Country</div> -->
								<!-- <div class="g-c">Address</div> -->
								<div class="g-c">Vendor</div>
								<div class="g-c">Category</div>
								<div class="g-c action" />
							</div>

							{#each $AddressBookInterface.data as recipient}
								{#if isRecipientIAddress(recipient)}
									<div class="g-r flex-wrap" on:mouseenter={handleMouseEnter} on:mouseleave={handleMouseLeave}>
										<div class="g-c mor3 flex-1 short">
											{recipient.name}
										</div>
										<div class="g-c mor3 flex-1 short">
											{recipient.company}
										</div>
										<!-- <div class="g-c mor3 flex-1">
										{recipient.country}
									</div> -->
										<!-- <div class="g-c mor3 flex-1">
										{recipient.address1}
										{recipient.city}
										{recipient.state}
										{recipient.zip}
									</div> -->
										<div class="g-c mor3 flex-1">
											{recipient.accountingVendor}
										</div>
										<div class="g-c mor3 flex-1">
											{recipient.accountingCategory}
										</div>
										<div class="g-c action">
											<div class="d-flex gap-1 jc-e">
												<Device type="desktop">
													<div class="d-flex gap-1 opacity0 ai-c">
														<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit" onClick={() => addRecipients(recipient.id)} />
														<Button icon="clipboard" size="sm" kind="default" data-tip="Clone" onClick={() => clone(recipient.id)} />
													</div>
												</Device>
												<Context
													items={[
														{ text: 'Edit', onClick: () => addRecipients(recipient.id) },
														{ text: 'Clone', onClick: () => clone(recipient.id) },
														{ text: 'Delete', onClick: () => showDialog(recipient), class: 'text-danger' }
													]}
												/>
											</div>
										</div>
									</div>
								{/if}
							{/each}
						</DataGrid>
					</div>
				</div>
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
		titleClass="jc-c"
		text={typeof passData != 'number' ? passData.name : ''}
		on:submit={() => {
			if (typeof passData != 'number') core.removeRecipient(passData.id);
		}}
		on:close={() => handleClose()}
	/>
{/if}

<style>
	@media (min-width: 1401px) {
		:global(.short) {
			max-width: 215px;
		}
	}
	@media (min-width: 1201px) and (max-width: 1400px) {
		:global(.short) {
			max-width: 150px;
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
