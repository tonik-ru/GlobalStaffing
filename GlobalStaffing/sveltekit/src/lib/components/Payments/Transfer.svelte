<script lang="ts">
	import { onMount, createEventDispatcher } from 'svelte';
	import { SvgIcon, Toggle, ToggleSwitch, ToggleButton, Input, Dropdown, SectionReveal, Steps, Step, Tip, Button, ModalHandler, Label } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import AmountScreen from './AmountScreen.svelte';
	import Estimates from './Estimates.svelte';
	import { gotoAdvanced } from '$lib/services/utilities/urls';
	import { PaymentsInterface, type Payments } from './services';
	import TransactionSuccessMessage from './Components/TransactionSuccessMessage.svelte';

	export let payments: Payments;

	export let startingSourceID: number = 0;
	export let startingDestinationID: number = 0;

	const dispatch = createEventDispatcher();

	let isMounted = false;

	onMount(() => {
		if (startingSourceID && $PaymentsInterface.transactionInput.fromAccountID <= 0) {
			$PaymentsInterface.transactionInput.fromAccountID = startingSourceID;
			startingSourceID = 0;
		}
		if (startingDestinationID && $PaymentsInterface.transactionInput.toAccountID <= 0) {
			$PaymentsInterface.transactionInput.toAccountID = startingDestinationID;
			startingDestinationID = 0;
		}
		dispatch('load');
		isMounted = true;
	});
</script>

{#if isMounted}
	<div id="wiz_transfer" class="row g-4 g-lg-3">
		{#if !$PaymentsInterface.ui.transactionSuccess}
			{#if $PaymentsInterface.ui.wizardStep == 1}
				<div class="col-12">
					<Dropdown
						allowInitialRun
						size="xl"
						search
						required
						placeholder={$PaymentsInterface.objects.fromAccounts.length ? 'Select Source' : 'No Funded Accounts Available'}
						accounts={$PaymentsInterface.objects.fromAccounts}
						label="Source"
						disabled={!$PaymentsInterface.objects.fromAccounts.length}
						bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID}
						on:select={() => payments.wizardAccounts(1)}
					/>
				</div>
				<div class="col-12">
					<!-- ADD DEBIT CARD HERE AS WELL // TYPE 6-->
					<Dropdown
						size="xl"
						search
						required
						placeholder="Select Destination"
						accounts={$PaymentsInterface.objects.toAccounts}
						label="Destination"
						bind:selectedValue={$PaymentsInterface.transactionInput.toAccountID}
						on:select={() => payments.wizardAccounts(2)}
					/>
				</div>
			{:else if $PaymentsInterface.ui.wizardStep == 2}
				<AmountScreen {payments} />
			{:else if $PaymentsInterface.ui.wizardStep == 3 && $PaymentsInterface.objects.transactionSettings.transferEstimate && $PaymentsInterface.objects.transactionSettings.fromAccount && $PaymentsInterface.objects.transactionSettings.toAccount}
				<Estimates {payments} />
			{/if}
		{:else}
			<TransactionSuccessMessage />
		{/if}
	</div>
{/if}
