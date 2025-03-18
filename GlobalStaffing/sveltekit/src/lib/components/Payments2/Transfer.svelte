<script lang="ts">
	import { onMount, createEventDispatcher } from 'svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import { PaymentsInterface, eWizardStep} from './services';

	let isMounted = false;

	onMount(() => {
		// if (startingSourceID && $PaymentsInterface.transactionInput.fromAccountID <= 0) {
		// 	$PaymentsInterface.transactionInput.fromAccountID = startingSourceID;
		// 	startingSourceID = 0;
		// }
		// if (startingDestinationID && $PaymentsInterface.transactionInput.toAccountID <= 0) {
		// 	$PaymentsInterface.transactionInput.toAccountID = startingDestinationID;
		// 	startingDestinationID = 0;
		// }
		// dispatch('load');
		isMounted = true;
	});
</script>

{#if isMounted}
	{#if $PaymentsInterface.ui.wizardStep == eWizardStep.Source}
			<Dropdown
				allowInitialRun
				size="xl"
				search
				required
				placeholder={$PaymentsInterface.accounts.fromList.length ? 'Select Source' : 'No Funded Accounts Available'}
				accounts={$PaymentsInterface.accounts.fromList}
				label="Source"
				disabled={!$PaymentsInterface.accounts.fromList.length}
				bind:selectedValue={$PaymentsInterface.transaction.fromAccountID}
				on:select={() => $PaymentsInterface.accountsInit(1)}
			/>
			<!-- ADD DEBIT CARD HERE AS WELL // TYPE 6-->
			<Dropdown
				size="xl"
				search
				required
				placeholder="Select Destination"
				accounts={$PaymentsInterface.accounts.toList}
				label="Destination"
				bind:selectedValue={$PaymentsInterface.transaction.toAccountID}
				on:select={() => $PaymentsInterface.accountsInit(2)}
			/>
	{/if}
{/if}
