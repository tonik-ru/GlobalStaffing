<script lang="ts">
	import { onMount } from 'svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import { PaymentsInterface } from './services';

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
		placeholder={$PaymentsInterface.accounts.fromList.length ? 'Select Source' : 'No Funded Accounts Available'}
		accounts={$PaymentsInterface.accounts.fromList}
		label="Source Wallet"
		disabled={!$PaymentsInterface.accounts.fromList.length}
		bind:selectedValue={$PaymentsInterface.transaction.fromAccountID}
		on:select={() => $PaymentsInterface.accountsInit(1)}
	/>
	<Dropdown
		size="xl"
		search
		required
		placeholder="Select Destination"
		accounts={$PaymentsInterface.accounts.toList}
		label="Destination Wallet"
		bind:selectedValue={$PaymentsInterface.transaction.toAccountID}
		on:select={() => $PaymentsInterface.accountsInit(2)}
	/>
{/if}
