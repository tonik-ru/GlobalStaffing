<script lang="ts">
	import { get } from 'svelte/store';
	import { PaymentsInterface } from './services';
	import { onMount } from 'svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';

	let isMounted = false;
	let isLoading = false;
	onMount(async () => {
		isLoading = true;
		await $PaymentsInterface.invoices.loadInvoices();
		isLoading = false;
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
	{#if isLoading}
		<div class="d-flex flex-column gap-2">
			<ContentLoader height="20" />
			<ContentLoader height="10" width="80%" />
			<ContentLoader height="20" className="mt-2" />
			<ContentLoader height="10" width="80%" />
		</div>
	{:else}
		<Dropdown
			label="Invoices Awaiting Payment"
			size="xl"
			search
			required
			placeholder={$PaymentsInterface.invoices.incomingInvoices?.length ? 'Select Available Invoice' : 'No Invoices Found'}
			items={$PaymentsInterface.invoices.incomingInvoices}
			itemsConstructor="text:publicURL,value:publicURL"
			bind:selectedValue={$PaymentsInterface.transaction.invoicePublicURL}
		/>
	{/if}
{/if}
