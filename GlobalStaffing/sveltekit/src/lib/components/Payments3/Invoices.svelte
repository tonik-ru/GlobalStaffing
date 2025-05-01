<script lang="ts">
	import { get } from 'svelte/store';
	import { PaymentsInterface } from './services';
	import { onMount } from 'svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import Format, { FormatString } from '$services/utilities/format';
	import { Dates } from '$services/utilities/dates';
	import Link from '$components/elements/Link.svelte';
	import InvoiceStatus from '$components/Invoices/InvoiceStatus.svelte';
	import Label from '$elements/Label.svelte';
	import Button from '$elements/Button.svelte';
	import { goto } from '$app/navigation';
	import { removeURLQuery } from '$lib/services/utilities/urls';
	let isMounted = false;
	let isLoading = false;
	onMount(async () => {
		isLoading = true;
		const urlInvoicePass = String($PaymentsInterface.transaction.invoicePublicURL);
		// $PaymentsInterface = await $PaymentsInterface.invoices.loadInvoices({ state: $PaymentsInterface, purgeCache: true });

		if (urlInvoicePass) {
			const invoice = $PaymentsInterface.invoices.incomingInvoices.find((i) => decodeURIComponent(i.publicURL) === decodeURIComponent(urlInvoicePass));
			if (invoice) {
				await handleSelectInvoice(invoice);
			} else {
				$PaymentsInterface.transaction.invoicePublicURL = '';
				removeURLQuery('id');
			}
		}
		isLoading = false;
		isMounted = true;
	});

	const handleSelectInvoice = async (item: iInvoiceV2) => {
		await $PaymentsInterface?.clearEstimate();
		$PaymentsInterface.transaction.invoicePublicURL = item.publicURL;
		$PaymentsInterface.invoices.selectedInvoice = item;
	};
</script>

{#if isMounted}
	<Dropdown
		allowInitialRun
		size="xl"
		search
		disabled={!$PaymentsInterface.accounts.fromList?.length}
		required
		placeholder={$PaymentsInterface.accounts.fromList?.length ? 'Select Source' : 'No Source Wallets Available'}
		accounts={$PaymentsInterface.accounts.fromList}
		label="Source Wallet"
		bind:selectedValue={$PaymentsInterface.transaction.fromAccountID}
		on:select={() => $PaymentsInterface?.accountsInit(1)}
	/>

	<div class="d-flex flex-column gap-2">
		<div class="d-flex flex-row gap-2 ai-c jc-between">
			<Label text="Invoices Awaiting Payment" />
			<Button text="Manage Invoices" kind="default wire" size="xs" icon="external-link" iconSize={12} iconClass="me-1" onClick={() => goto('invoices')} />
		</div>
		<div class="d-flex flex-column gap-1">
			{#each $PaymentsInterface.invoices.incomingInvoices as item}
				{#if item}
					<div
						class="d-flex flex-row gap-2 ai-c jc-between w100 overflow-hidden b-1 px-3 py-2 b-r h-primary-light c-p"
						class:active={$PaymentsInterface.transaction.invoicePublicURL === item.publicURL}
						on:click={() => handleSelectInvoice(item)}
						on:keydown={(e) => {
							if (e.key === 'Enter') {
								handleSelectInvoice(item);
							}
						}}
						role="button"
						tabindex="0"
					>
						<div class="d-flex flex-row gap-2 ai-c jc-s overflow-hidden text-truncate w100">
							<div class="d-flex flex-column fs90" style="width: 80px;">
								<span class="fs85">
									{FormatString.Date(item.invoiceDate)}
								</span>
								<span class="fs80 text-neutral">
									{Dates.DueDays(item.invoiceDate, item.dueDate)}
								</span>
							</div>
							<div class="d-flex flex-column fs95 lh-sm">
								<span class="t-5">
									{item.toCustomer.company}
								</span>
								<span class="fs80 text-neutral t-4">
									ID: {item.id}
									{#if item.memo}
										| Note: {item.memo}
									{/if}
								</span>
							</div>

							<div class="d-flex flex-column ms-auto jc-c ai-e text-default">
								<span class="fs90 t-6">
									{FormatString.Currency(item.totalValue, { forceCrypto: true, currency: item.toCustonmerCoinCode })}
								</span>
								<InvoiceStatus className="fs90 db" status={item.invoiceStatus} size={12} />
							</div>
						</div>
					</div>
				{/if}
			{/each}
		</div>

		<!-- <Dropdown
			label="Invoices Awaiting Payment"
			size="xl"
			search
			required
			placeholder={$PaymentsInterface.invoices.incomingInvoices?.length ? 'Select Available Invoice' : 'No Invoices Found'}
			items={$PaymentsInterface.invoices.incomingInvoices}
			itemsConstructor="text:id,value:publicURL"
			itemAddonSubText="publicURL"
			bind:selectedValue={$PaymentsInterface.transaction.invoicePublicURL}
			on:select={() => $PaymentsInterface.invoices.loadInvoice()}
		>
			<svelte:fragment slot="dropdownItem" let:item>
				{#if item}
					<div class="d-flex flex-row gap-1 ai-c jc-between w100 overflow-hidden">
						<div class="d-flex flex-row gap-2 ai-c jc-s overflow-hidden text-truncate w100">
							<div class="d-flex flex-column fs90" style="min-width: 80px;">
								<span>
									{FormatString.Date(item.invoiceDate)}
								</span>
								<span class="fs80 text-neutral">
									{Dates.DueDays(item.invoiceDate, item.dueDate)}
								</span>
								<InvoiceStatus className="fs90 db" status={item.invoiceStatus} />
							</div>
							<div class="d-flex flex-column fs90">
								<span>
									{item.toCustomer.company}
								</span>
								<span class="fs80 text-neutral t-4">
									{item.memo}
								</span>
							</div>
							<div class="d-flex flex-column fs100 ms-auto jc-c ai-e text-default">
								<span>
									{FormatString.Currency(item.totalValue, { forceCrypto: true, currency: item.toCustonmerCoinCode })}
								</span>
								<span class="fs70 text-neutral t-4">ID: {item.id}</span>
							</div>
						</div>
					</div>
				{/if}
			</svelte:fragment>
		</Dropdown> -->
		<!-- {#if selectedInvoice}
			<div class="d-flex flex-row gap-1 b-r bg-lightgrey p-3">
				<div class="d-flex flex-column gap-1 ai-s jc-s w100 overflow-hidden">
					<span class="fs80 text-neutral">Invoice ID: {selectedInvoice.id}</span>
					<span class="fs90 t-6 lh-sm">
						Recipient: {selectedInvoice.toCustomer.company}
						<span class="fs80 text-neutral t-4 d-flex flex-row">
							{selectedInvoice.toCustomer.address1}
							{selectedInvoice.toCustomer.address2 ? `, ${selectedInvoice.toCustomer.address2}` : ''}
							{selectedInvoice.toCustomer.city ? `, ${selectedInvoice.toCustomer.city}` : ''}
							{selectedInvoice.toCustomer.state ? `, ${selectedInvoice.toCustomer.state}` : ''}
							{selectedInvoice.toCustomer.zip ? `, ${selectedInvoice.toCustomer.zip}` : ''}
						</span>
					</span>
				</div>
				<div class="d-flex flex-column fs100 ms-auto jc-c ai-e text-default nowrap">
					<span class="fs80 text-neutral">Invoice Total</span>
					<span class="t-6">
						{FormatString.Currency(selectedInvoice.totalValue, { forceCrypto: true, currency: selectedInvoice.toCustonmerCoinCode })}
					</span>
					<span class="fs80 lh-1 text-neutral text-underline">
						<Link icon="external-link" iconSize={10} iconClass="me-1" href={`invoice?url=${selectedInvoice.publicURL}`} target="_blank">View Invoice</Link>
					</span>
				</div>
			</div>
		{/if} -->
	</div>
{:else if isLoading}
	<div class="d-flex flex-column gap-2">
		<ContentLoader height="20" />
		<ContentLoader height="50" width="100%" />
		<ContentLoader height="20" className="mt-2" />
		<ContentLoader height="50" width="100%" />
	</div>
{/if}
