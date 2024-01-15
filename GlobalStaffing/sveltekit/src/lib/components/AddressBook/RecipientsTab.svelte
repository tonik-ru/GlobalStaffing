<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Context, Grid, Row, RowGroup, Device, ModalHandler, Label, Modal } from '$lib/services/elements';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { AddressBook, AddressBookInterface, ProfileInterface } from './services';
	import { onMount, onDestroy } from 'svelte';
	import MissingData from '../MissingData.svelte';
	import RecipientModal from '../Invoices/RecipientModal.svelte';
	import { device } from '$lib/services/utilities/general';
	import Destination from '$lib/components/Payments/Components/Destination.svelte';
	import EditDestination from '$lib/components/Payments/Components/EditDestination.svelte';
	import { profileArchive, profileRemove } from './services';
	import { NewProfile } from '../Payments/services';

	const addressBook = new AddressBook();

	let activeComponent = 'Recipients';
	let modalOpen = false;
	let modalDialogOpen = false;
	let passData: iProfileViewFull | iAddress | number;
	let isClone = false;

	onMount(async () => {
		await addressBook.loadRecipients();
	});

	onDestroy(async () => {
		await addressBook.destroyRecipients();
	});

	const rowActions = (event: UI.mouseEventH, show: boolean) => {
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
		await addressBook.loadRecipients();
		passData = -1;
		modalOpen = false;
		isClone = false;
	};
	const showDialog = async (e: iProfileViewFull | iAddress) => {
		modalDialogOpen = true;
		passData = e;
	};

	const isRecipientIAddress = (recipient: iProfileViewFull | iAddress): recipient is iAddress => {
		return 'accountingCategory' in recipient;
	};

	const returnAddressCategory = (categoryID) => {
		const addresses = $AddressBookInterface.objects.addressCategories;
		let cat = '';
		if (addresses.length) {
			const address = addresses.find((i) => i.ID === categoryID);
			if (address) {
				cat = address.Value as string;
			}
		}
		return cat;
	};
</script>

{#if $AddressBookInterface.states.isLoad && $AddressBookInterface.recipients && $AddressBookInterface.recipients.length > 0}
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
			<!-- put destinations on toggles and have tolggl all somewhere-->
			<div class="pb-4" class:px-4={$device.desktop}>
				<div class="container page_main">
					<div class="dt w100">
						<Grid search sortable mobileColumnsIndex="0,6" className="mb-0" componentClass="tlf fs90" let:gridWidth>
							<div class="g-h">
								<div class="g-c w30">Name</div>
								<div class="g-c w30">Company</div>
								<!-- <div class="g-c">Country</div> -->
								<!-- <div class="g-c">Address</div> -->
								<!-- <div class="g-c">Destinations</div> -->
								<!-- profile-->
								<div class="g-c">Category</div>
								<!-- address category-->
								{#if $AddressBookInterface.states.qboExists}
									<div class="g-c">QBO</div>
								{/if}
								<div class="g-c action" />
							</div>

							{#each $AddressBookInterface.recipients.filter((i) => !i._hidden) as recipient}
								{#if isRecipientIAddress(recipient)}
									<RowGroup name={recipient.name} toggle={recipient.profiles.length ? true : false} height={false}>
										<svelte:fragment slot="cells">
											{#if !recipient.profiles.length}
												<div class="g-c mor3 flex-1 short t-6">
													{recipient.name}
												</div>
											{/if}
											<div class="g-c mor3 flex-1 short">
												{recipient.company}
											</div>
											<div class="g-c mor3 flex-1">
												{returnAddressCategory(recipient.categoryID)}
											</div>
											{#if $AddressBookInterface.states.qboExists}
												<div class="g-c mor3 flex-1">
													{recipient.accountingCategory}
												</div>
											{/if}
											<div class="g-c action">
												<div class="d-flex gap-1 jc-e">
													<Context
														items={[
															{ text: 'Edit', onClick: () => addRecipients(recipient.id) },
															{ text: 'Clone', onClick: () => clone(recipient.id) },
															{ text: 'Delete', onClick: () => showDialog(recipient), class: 'text-danger' }
														]}
													/>
												</div>
											</div>
										</svelte:fragment>
										{#if recipient.profiles.length}
											<Row indentLevel={2} singleCell singleCellWidth={gridWidth}>
												<div>
													<Label text="{recipient.name} Destinations" />
												</div>
												{#each recipient.profiles as profile}
													<Destination
														bind:recipient
														bind:profile
														selectedProfileID={profile.id}
														editProfileFunction={() => addressBook.editProfile(profile.id, recipient, false)}
														removeProfileFunction={async () => {
															await profileRemove(profile);
															await addressBook.loadRecipients();
														}}
														archiveProfileFunction={async () => {
															await profileArchive(profile);
															await addressBook.loadRecipients();
														}}
													/>
												{/each}
											</Row>
										{/if}
									</RowGroup>
								{/if}
							{/each}
						</Grid>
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
	<RecipientModal bind:open={modalOpen} title={'Add Recipient'} data={passData} on:close={() => handleClose()} {isClone} />
{/if}

{#if $ProfileInterface.ui.editProfile}
	<Modal
		bind:open={$ProfileInterface.ui.editProfile}
		kind="crystal"
		title="Edit Profile"
		on:submit={async () => {
			await addressBook.saveProfile($NewProfile);
			await addressBook.loadRecipients();
		}}
		keepOpen={false}
	>
		<EditDestination
			bind:profile={$ProfileInterface.profile}
			bind:NewRecipient={$ProfileInterface.recipient}
			reinitializePayments
			reinitializePaymentsType={$ProfileInterface.ui.newProfile ? 'new' : 'edit'}
		/>
	</Modal>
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
		on:submit={async () => {
			if (typeof passData != 'number') await addressBook.removeRecipient(passData.id);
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
