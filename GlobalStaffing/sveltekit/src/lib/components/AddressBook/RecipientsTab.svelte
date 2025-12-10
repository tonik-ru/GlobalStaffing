<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import Context from '$lib/components/elements/Context.svelte';
	import Grid from '$lib/components/elements/DataGrid/Grid.svelte';
	import Row from '$lib/components/elements/DataGrid/Row.svelte';
	import RowGroup from '$lib/components/elements/DataGrid/RowGroup.svelte';
	import ModalHandler from '$lib/components/modals/ModalHandler.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { AddressBook, AddressBookInterface, ProfileInterface } from './services';
	import { onMount, onDestroy } from 'svelte';
	import MissingData from '../MissingData.svelte';
	import RecipientModal from '../Invoices/RecipientModal.svelte';
	import { device, jumpTo } from '$lib/services/utilities/general';
	import Destination from '$lib/components/Payments/Components/Destination.svelte';
	import EditDestination from '$lib/components/Payments/Components/EditDestination.svelte';
	import { profileArchive, profileRemove } from './services';
	import { NewProfile } from '../Payments/services';
	import { route } from '$lib/services/utilities/stores';

	const addressBook = new AddressBook();

	let modalOpen = false;
	let modalDialogOpen = false;
	let passData: iProfileViewFull | iAddress | number;
	let isClone = false;

	let goToRecipient;

	onMount(async () => {
		await addressBook.loadRecipients();
		goToRecipient = Number($route?.params?.id);

		if (goToRecipient) {
			let el: HTMLElement | null = document.querySelector(`[data-anchor="${goToRecipient}"]`);
			if (el) {
				jumpTo(el, { offset: -100 });
			}
		}
	});

	onDestroy(async () => {
		await addressBook.destroyRecipients();
	});

	const handleClose = async () => {
		await addressBook.loadRecipients();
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
		if (addresses?.length) {
			const address = addresses.find((i) => i.ID === categoryID);
			if (address) {
				cat = address.Value as string;
			}
		}
		return cat;
	};

	let searchString = '';
	let isSearching = false;
	$: items = Array.isArray($AddressBookInterface?.recipients) ? $AddressBookInterface.recipients.filter((i) => !i._hidden) : [];
	$: searchFiltered = [] as any[];
	$: if (searchString && !isSearching) {
		items = searchFiltered;
	} else {
		items = Array.isArray($AddressBookInterface?.recipients) ? $AddressBookInterface.recipients.filter((i) => !i._hidden) : [];
	}
</script>

{#if $AddressBookInterface.states.isLoad && $AddressBookInterface.recipients && $AddressBookInterface.recipients.length > 0}
	<Grid
		search
		searchItems={$AddressBookInterface.recipients.filter((i) => !i._hidden)}
		bind:searchResultItems={searchFiltered}
		bind:searchString
		bind:isSearching
		sortable
		mobileColumnsIndex="0,6"
		componentClass="tlf fs90"
		let:gridWidth
	>
		<div class="g-h">
			<div class="g-c w30">Name</div>
			<div class="g-c w30">Company</div>
			<div class="g-c">Category</div>
			{#if $AddressBookInterface.states.qboExists}
				<div class="g-c">QBO</div>
			{/if}
			<div class="g-c action" />
		</div>

		{#each items as recipient}
			{#if isRecipientIAddress(recipient)}
				<RowGroup
					data-anchor={recipient.id}
					name={recipient.name}
					toggle={recipient.profilesFull.length ? true : false}
					open={goToRecipient === recipient.id || searchFiltered?.find((i) => i.id === recipient.id) ? true : false}
					height={false}
				>
					<svelte:fragment slot="cells">
						{#if !recipient.profilesFull.length}
							<div class="g-c mor3 short t-6 flex-1">
								{recipient.name}
							</div>
						{/if}
						<div class="g-c mor3 short flex-1">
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
							<div class="flex justify-end gap-1">
								<Context
									size="xs"
									iconSize={14}
									items={[
										{ text: 'Edit', onClick: () => addressBook.newRecipient(recipient.id) },
										{ text: 'Clone', onClick: () => addressBook.newRecipient(recipient.id, true) },
										{ text: 'Delete', onClick: () => showDialog(recipient), class: 'text-danger' }
									]}
								/>
							</div>
						</div>
					</svelte:fragment>
					{#if recipient.profilesFull.length}
						<Row indentLevel={2} singleCell singleCellWidth={gridWidth}>
							<div>
								<Label text="{recipient.name} Destinations" />
							</div>
							{#each recipient.profilesFull as profile}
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
{:else if $AddressBookInterface.states.isLoad && $AddressBookInterface.states.missingData}
	<MissingData title="No Recipients" text="Add your first recipient." buttonText="Add Recipients" onClick={() => addressBook.newRecipient()} />
{:else}
	<div class="page_main container mb-5">
		<ActivityLoader />
	</div>
{/if}

{#if $AddressBookInterface.newRecipient.modalOpen}
	<RecipientModal
		bind:open={$AddressBookInterface.newRecipient.modalOpen}
		title="Add Recipient"
		data={$AddressBookInterface.newRecipient.id}
		on:close={() => handleClose()}
		bind:isClone={$AddressBookInterface.newRecipient.isClone}
	/>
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
		<div class="row g-3">
			<EditDestination
				bind:profile={$ProfileInterface.profile}
				bind:NewRecipient={$ProfileInterface.recipient}
				reinitializePayments
				reinitializePaymentsType={$ProfileInterface.ui.newProfile ? 'new' : 'edit'}
			/>
		</div>
	</Modal>
{/if}

{#if modalDialogOpen}
	<ModalHandler
		kind="crystal"
		singleAction={false}
		bind:open={modalDialogOpen}
		title={'Are you sure you want to remove this recipient?'}
		actionText={'Remove'}
		actionKind="danger"
		contentClass="text-center pb-2"
		titleClass="justify-center"
		text={typeof passData != 'number' ? 'Recipient: ' + passData.name : ''}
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
