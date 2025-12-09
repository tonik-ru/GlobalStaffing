<script lang="ts">
	import { onMount } from 'svelte';
	import { eDestinationTypes } from '$services/misc/types';
	import { PaymentsStore, Payments, eDestinationsWizard } from './services';

	import Label from '$elements/Label.svelte';
	import TicketsGroup from '$elements/TicketsGroup.svelte';
	import Destination from './Components/Destination.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Button from '$elements/Button.svelte';
	import WalletConfig from './Components/WalletConfig.svelte';
	import SpritzConfig from './Components/SpritzConfig.svelte';
	import ToggleButton from '$elements/ToggleButton.svelte';

	const payments = new Payments();
	let isMounted = false;

	onMount(() => {
		isMounted = true;
	});
</script>

{#if isMounted}
	<div class="d-flex flex-column mb-4">
		<Label text="Recipient" />
		<span class="d-flex flex-row gap-2 ai-c fs100 t-6">
			<span class="bg-default p-1 br-100 d-flex ai-c jc-c" style="width:30px; height:30px;"><SvgIcon icon="outline/users" size={14} /></span>
			<span class="text-break position-relative lh-sm">{$PaymentsStore.recipient.name}</span>
		</span>
	</div>

	{#if $PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.New || $PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
		<div class="d-flex flex-row gap-2 ai-c mb-3 mt-2 jc-between">
			{#if $PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.New}
				<h7 class="fs90 lh-sm">New Destination Information</h7>
			{:else}
				<h7 class="fs90 lh-sm">Edit Destination Information</h7>
			{/if}
		</div>
		<div class="d-flex flex-column gap-3">
			{#if $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.New}
				<div class="d-flex flex-column gap-2 jc-s ai-s">
					<ToggleButton
						equalButtonSize
						className="w100"
						nav
						size="sm"
						iconSize={14}
						items={[
							{ text: 'Wallet', value: eDestinationTypes.Wallet, icon: 'outline/wallet' },
							{ text: 'Spritz', value: eDestinationTypes._SpritzUniversal, icon: 'outline/plug' }
						]}
						bind:selectedValue={$PaymentsStore.ui.settings.destinations.type}
						forceInitialRun
						on:select={() => payments.recipientDestinationsNewTypeInit()}
					/>
				</div>
			{/if}

			{#if $PaymentsStore.ui.settings.destinations.type === eDestinationTypes.Wallet || $PaymentsStore.ui.settings.destinations.type === eDestinationTypes.Withdraw}
				<WalletConfig mode="addressbook" />
			{:else if $PaymentsStore.ui.settings.destinations.type === eDestinationTypes._SpritzUniversal || $PaymentsStore.ui.settings.destinations.type === eDestinationTypes.SpritzBank || $PaymentsStore.ui.settings.destinations.type === eDestinationTypes.SpritzCard || $PaymentsStore.ui.settings.destinations.type === eDestinationTypes.SpritzBill}
				<SpritzConfig />
			{/if}
		</div>
	{:else}
		<div class="d-flex flex-row gap-2 ai-c mb-2 mt-2 jc-between">
			<h7 class="fs90 lh-sm">Available Destinations</h7>
			<Button
				kind="primary"
				icon="add-plus"
				iconAlign="right"
				size="sm"
				iconSize={12}
				text="Add Destination"
				className="fs80 t-6"
				onClick={() => payments.recipientDestinationsNew($PaymentsStore.recipient.id)}
			/>
		</div>
		{#if $PaymentsStore.recipient && Array.isArray($PaymentsStore.recipient.profilesFull)}
			<div class="d-flex flex-column gap-2">
				{#if $PaymentsStore.recipient.profilesFull.length > 0}
					{#each $PaymentsStore.recipient.profilesFull.sort((a, b) => (b.active ? 1 : 0 - (a.active ? 1 : 0))) as profile}
						<Destination
							selectable={false}
							bind:recipient={$PaymentsStore.recipient}
							bind:profile
							editProfileFunction={() => payments.recipientDestinationsEdit(profile.id)}
							removeProfileFunction={() => payments.recipientDestinationsRemove(profile)}
							archiveProfileFunction={() => payments.recipientDestinationsArchive(profile)}
						/>
					{/each}
				{:else}
					<div class="d-flex flex-column gap-2 ai-c jc-c p-3 b-1 b-r mt-2">
						<span class="fs90 lh-sm">No destinations found</span>
					</div>
				{/if}
			</div>
		{/if}
	{/if}
{/if}
