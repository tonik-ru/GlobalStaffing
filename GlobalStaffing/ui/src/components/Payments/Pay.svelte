<script type="ts">
	import { onMount } from 'svelte';
	import { SvgIcon, Toggle, ToggleSwitch, ToggleButton, Input, Dropdown, SectionReveal, Label, Step, Tip, Button, ModalHandler, Ticket, TicketsGroup } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import AmountScreen from './AmountScreen.svelte';
	import Estimates from './Estimates.svelte';

	export let PaymentsInterface: any = [];
	export let payments: any = [];

	let revealAdvanced = false;
</script>

<div id="wiz_transfer" class="row g-3">
	{#if !$PaymentsInterface.ui.transactionSuccess}
		{#if $PaymentsInterface.ui.wizardStep == 1}
			IN DEVELOPMENT
			<div class="col-12">
				<Dropdown
					size="xl"
					search
					required
					placeholder="Select Source"
					accounts={$PaymentsInterface.objects.fromAccounts}
					label="Source of payment"
					bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID} />
			</div>
			<div class="col-12">
				<Input
					label="Who are you paying?"
					size="xl"
					autoComplete={$PaymentsInterface.objects.recipients || []}
					acConstructor="text:name,value:id"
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
			<!-- {$PaymentsInterface.profile.id}
			{JSON.stringify($PaymentsInterface.profile['data'])} -->
			{#if $PaymentsInterface.ui.newRecipient}
				new
			{:else}
				<div class="col-12">
					{#if $PaymentsInterface.ui.newProfile}
						new
					{:else}
						<Label text="How do you want to pay?" />
						<!-- on:destroy={() => payments.getProfile()} -->
						<TicketsGroup group={$PaymentsInterface.recipient.id} bind:value={$PaymentsInterface.profile.id} className="d-flex flex-column gap-2">
							{#each $PaymentsInterface.objects.profiles as profile}
								<Ticket value={profile.id} selectable group={$PaymentsInterface.recipient.id} bind:groupSelectedValue={$PaymentsInterface.profile.id}>
									<div class="d-flex gap-2 align-items-center">
										<SvgIcon coinCode={profile.toCoinCode} showCoinCode={false} size={30} />
										<div>
											<span class="db fs70 lh-1 text-muted">{profile.toCoinCode} Wallet</span>
											<span class="db fs110 lh-1 mb-1">{profile.name}</span>
											<span class="db fs85 lh-1">{profile.toAddress}</span>
										</div>
									</div>
								</Ticket>
							{/each}
						</TicketsGroup>
					{/if}
					<Button
						text={$PaymentsInterface.ui.newProfile ? 'Select Existing Destintation' : 'Add New Destination'}
						kind="default"
						icon={$PaymentsInterface.ui.newProfile ? 'arrow-left' : 'add-plus'}
						iconSize={20}
						className="w100 mt-3"
						size="xl"
						onClick={() => {
							$PaymentsInterface.profile.id = undefined;
							$PaymentsInterface.profile.data = undefined;
							$PaymentsInterface.ui.newProfile = !$PaymentsInterface.ui.newProfile;
						}} />
				</div>
			{/if}
		{:else if $PaymentsInterface.ui.wizardStep == 3}
			<AmountScreen {PaymentsInterface} {payments} />
		{:else if $PaymentsInterface.ui.wizardStep == 4}
			<Estimates {PaymentsInterface} {payments} />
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
