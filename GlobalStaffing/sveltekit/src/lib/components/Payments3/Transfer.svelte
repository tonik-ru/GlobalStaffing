<script lang="ts">
	import { onMount } from 'svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import { PaymentsStore, Payments } from './services';

	const PaymentsService = new Payments();
	let isMounted = false;

	onMount(() => {
		isMounted = true;
	});
</script>

{#if isMounted}
	<Dropdown
		allowInitialRun
		size="xl"
		search
		required
		placeholder={$PaymentsStore.accounts.fromList.length ? 'Select Source' : 'No Funded Accounts Available'}
		accounts={$PaymentsStore.accounts.fromList}
		label="Source Wallet"
		disabled={!$PaymentsStore.accounts.fromList.length}
		bind:selectedValue={$PaymentsStore.transaction.fromAccountID}
		on:select={() => PaymentsService.accountsInit(1)}
	/>

	<Dropdown
		size="xl"
		search
		required
		placeholder="Select Destination"
		accounts={$PaymentsStore.accounts.toList}
		label="Destination Wallet"
		bind:selectedValue={$PaymentsStore.transaction.toAccountID}
		on:select={() => PaymentsService.accountsInit(2)}
	/>
{/if}
