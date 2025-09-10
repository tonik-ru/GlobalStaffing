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
	<h6 class="d-flex flex-row gap-2 ai-s mb-4 mt-1">
		<SvgIcon icon="outline/users" size={18} /><span class="text-break p-r lh-sm" style="margin-left:2px; ">{$PaymentsStore.recipient.name}</span>
	</h6>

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
