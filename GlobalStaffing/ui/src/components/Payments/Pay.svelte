<script type="ts">
	import { onMount } from 'svelte';
	import { SvgIcon, Toggle, ToggleSwitch, ToggleButton, Input, Dropdown, SectionReveal, Label, Step, Tip, Button, ModalHandler, Ticket, TicketsGroup } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';

	export let PaymentsInterface: any = [];
	export let payments: any = [];

	let revealAdvanced = false;
</script>

<div id="wiz_transfer" class="row g-3">
	{#if !$PaymentsInterface.ui.transactionSuccess}
		{#if $PaymentsInterface.ui.wizardStep == 1}
			IN DEVELOPMENT
			<div class="col-12">
				<Input
					label="Who are you paying?"
					size="xl"
					autoComplete={$PaymentsInterface.objects.recipients || []}
					acConstructor="text:name,value:id"
					autoFocus
					required
					placeholder="Recipient's name"
					bind:value={$PaymentsInterface.recipient.name}
					bind:acItemNoMatch={$PaymentsInterface.ui.newRecipient}
					bind:acSelect={$PaymentsInterface.recipient.id}
					icon={$PaymentsInterface.ui.newRecipient ? 'user-add' : 'user-full'}
					iconSize={16}>
					<svelte:fragment slot="acTop">
						<div class="d-flex flex-row gap-1 p-3 bg-default h-primary c-p">
							<SvgIcon icon="user-add" size={20} />
							<span class="fs110">
								Pay someone new: <b>{$PaymentsInterface.recipient.name}</b>
							</span>
						</div>
					</svelte:fragment>
				</Input>
			</div>
		{:else if $PaymentsInterface.ui.wizardStep == 2}
			{#if $PaymentsInterface.ui.newRecipient}
				new
			{:else}
				<div class="col-12">
					{#if $PaymentsInterface.ui.newProfile}
						new
					{:else}
						<Label text="How do you want to pay?" />
						{$PaymentsInterface.profile.id}
						<TicketsGroup group={$PaymentsInterface.recipient.id} bind:value={$PaymentsInterface.profile.id}>
							{#each $PaymentsInterface.objects.profiles as profile}
								<Ticket value={profile.id} selectable group={$PaymentsInterface.recipient.id}>
									<span>{profile.name}</span>
									<span>{profile.toAddress}</span>
								</Ticket>
							{/each}
						</TicketsGroup>
					{/if}
					<Button
						text={$PaymentsInterface.ui.newProfile ? 'Select Existing Destintation' : 'Add New Destination'}
						kind="default"
						className="w100"
						size="xl"
						onClick={() => {
							$PaymentsInterface.profile.id = undefined;
							$PaymentsInterface.ui.newProfile = !$PaymentsInterface.ui.newProfile;
						}} />
				</div>
			{/if}
		{/if}
	{:else}
		<div class="col-12">
			<SvgIcon icon="animated-success" size={80} className="AlignCenter" />
		</div>
	{/if}
</div>

<style>
	:global(.wiz_am_sw) {
		position: absolute;
		top: calc(50% - 25px);
		right: 0;
	}

	:global(.wiz_cc_dd) {
		top: 0;
		right: 0;
	}

	.wiz_transfer_estimate_ft {
		border: 1px solid var(--border-color);
		border-radius: 25px;
		width: 100%;
		max-width: 90%;
	}

	.wiz_t_estimate_tbl td {
		padding: 3px;
	}
</style>
