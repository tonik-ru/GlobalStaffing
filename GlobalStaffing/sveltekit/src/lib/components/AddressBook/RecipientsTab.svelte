<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import Context from '$lib/components/elements/Context.svelte';
	import Grid from '$lib/components/elements/DataGrid/Grid.svelte';
	import Row from '$lib/components/elements/DataGrid/Row.svelte';
	import RowGroup from '$lib/components/elements/DataGrid/RowGroup.svelte';
	import ModalHandler from '$lib/components/modals/ModalHandler.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { AddressBook, AddressBookInterface } from './services';
	import { onMount, onDestroy } from 'svelte';
	import MissingData from '../MissingData.svelte';
	import RecipientModal from '../Invoices/RecipientModal.svelte';
	import { device, jumpTo } from '$lib/services/utilities/general';
	import Destination from '$lib/components/Payments3/Components/Destination.svelte';
	import { profileArchive, profileRemove } from './services';
	import { Payments, PaymentsStore, eDestinationsWizard } from '../Payments3/services';
	import { route } from '$lib/services/utilities/stores';
	import { storeUpdate } from '$lib/services/utilities/stores';
	import SideModal from '$elements/SideModal.svelte';
	import RecipientDestinations from '$lib/components/Payments3/RecipientDestinations.svelte';
	import Button from '$lib/components/elements/Button.svelte';

	const addressBook = new AddressBook();
	const paymentsService = new Payments();

	let modalDialogOpen = false;
	let passData: iProfileViewFull | iAddress | number;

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

	const editDestination = async (profileID: number, recipient: iAddress) => {
		await storeUpdate(PaymentsStore, { recipient: recipient }, { replace: false });
		await paymentsService.recipientDestinationsEdit(profileID);
	};

	const handleDestinationsClose = async () => {
		await paymentsService.recipientDestinationFormClear();
		await addressBook.loadRecipients();
	};

	const handleDestinationsSave = async () => {
		const result = await paymentsService.recipientDestinationsSave();
		if (result) {
			await addressBook.loadRecipients();
		}
	};

	$: destinationInformationTitle = $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.New ? 'New Destination' : 'Destinations';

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
									editProfileFunction={() => editDestination(profile.id, recipient)}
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

{#if $PaymentsStore.ui.settings.destinations.modalOpen}
	<SideModal
		bind:open={$PaymentsStore.ui.settings.destinations.modalOpen}
		title={destinationInformationTitle}
		action={$PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.View}
		footerClass="gap-2"
		keepOpen
		on:submit={handleDestinationsSave}
		on:close={handleDestinationsClose}
	>
		<div slot="titleAdditional" class="ms-auto me-2 flex">
			<Button
				kind="default"
				icon="addressbook"
				iconAlign="right"
				iconSize={12}
				text="Recipient Info"
				size="xs"
				className="fs80 t-6"
				onClick={() => {
					$PaymentsStore.ui.settings.destinations.modalOpen = false;
					addressBook.newRecipient($PaymentsStore.recipient.id);
				}}
			/>
		</div>

		<RecipientDestinations />
		<div slot="actionButton">
			{#if $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.New}
				<Button
					kind="default"
					icon="arrow-left"
					iconAlign="left"
					iconSize={12}
					text="Back"
					size="lg"
					onClick={() => paymentsService.recipientDestinationsView($PaymentsStore.recipient.id)}
				/>
			{:else if $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit}
				<Button
					kind="default"
					icon="arrow-left"
					iconAlign="left"
					iconSize={12}
					text="Back"
					size="lg"
					onClick={() => paymentsService.recipientDestinationsView($PaymentsStore.recipient.id)}
				/>
			{/if}
		</div>
	</SideModal>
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
