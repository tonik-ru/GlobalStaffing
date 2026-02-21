<script lang="ts">
	import { get } from 'svelte/store';
	import { PaymentsStore, Payments } from './services';
	import { onMount } from 'svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import Format, { FormatString } from '$services/utilities/format';
	import { Dates } from '$services/utilities/dates';
	import Link from '$components/elements/Link.svelte';
	import InvoiceStatus from '$components/Invoices/InvoiceStatus.svelte';
	import Label from '$elements/Label.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Button from '$elements/Button.svelte';
	import { goto } from '$app/navigation';
	import { removeURLQuery } from '$lib/services/utilities/urls';
	let isMounted = false;
	let isLoading = false;
	const PaymentsService = new Payments();
	onMount(async () => {
		isLoading = true;
		const urlInvoicePass = String($PaymentsStore.transaction.invoicePublicURL);
		if (urlInvoicePass) {
			const invoice = $PaymentsStore.invoices.incomingInvoices.find((i) => decodeURIComponent(i.publicURL) === decodeURIComponent(urlInvoicePass));
			if (invoice) {
				await handleSelectInvoice(invoice);
			} else {
				$PaymentsStore.transaction.invoicePublicURL = '';
				removeURLQuery('id');
			}
		}
		isLoading = false;
		isMounted = true;
	});

	const handleSelectInvoice = async (item: iInvoiceV2) => {
		await PaymentsService.clearEstimate();
		$PaymentsStore.transaction.invoicePublicURL = item.publicURL;
		$PaymentsStore.invoices.selectedInvoice = item;
	};
</script>

{#if isMounted}
	<Dropdown
		allowInitialRun
		size="xl"
		search
		disabled={!$PaymentsStore.accounts.fromList?.length}
		required
		placeholder={$PaymentsStore.accounts.fromList?.length ? 'Select Source' : 'No Source Wallets Available'}
		accounts={$PaymentsStore.accounts.fromList}
		label="Source Wallet"
		bind:selectedValue={$PaymentsStore.transaction.fromAccountID}
		on:select={() => PaymentsService.accountsInit(1)}
	/>

	<div class="flex flex-col gap-2">
		<div class="flex flex-row items-center justify-between gap-2">
			<Label text="Invoices Awaiting Payment" />
			<!-- <Button text="Manage Invoices" kind="default wire" size="xs" icon="external-link" iconSize={12} iconClass="me-1" onClick={() => goto('invoices')} /> -->
		</div>
		<div class="flex flex-col gap-1">
			{#if $PaymentsStore.invoices.incomingInvoices.length}
				{#each $PaymentsStore.invoices.incomingInvoices as item}
					{#if item}
						<div
							class="b-1 b-r h-primary-light c-p flex w-full! flex-row items-center justify-between gap-2 overflow-hidden px-3 py-2"
							class:active={$PaymentsStore.transaction.invoicePublicURL === item.publicURL}
							on:click={() => handleSelectInvoice(item)}
							on:keydown={(e) => {
								if (e.key === 'Enter') {
									handleSelectInvoice(item);
								}
							}}
							role="button"
							tabindex="0"
						>
							<div class="flex w-full! flex-row items-center justify-start gap-2 truncate overflow-hidden">
								<div class="fs90 flex flex-col" style="width: 25%; max-width: 80px;">
									<span class="fs85">
										{FormatString.Date(item.invoiceDate)}
									</span>
									<span class="fs80 text-neutral">
										{Dates.DueDays(item.invoiceDate, item.dueDate)}
									</span>
								</div>
								<div class="fs95 lh-sm word-break-all flex flex-col truncate" style="width: 50%;">
									<span class="t-5">
										{item.toCustomer.company}
									</span>
									<span class="fs80 text-neutral t-4 flex flex-row items-center gap-1">
										ID: {item.id}
										{#if item.memo}
											| Note: {item.memo}
										{/if}
										{#if item.toCoinCode || item.toNetwork}
											|
											<span class=" text-neutral lh-1 flex items-center gap-1">
												Requested Currency:
												{#if item.toCoinCode}
													<SvgIcon coinCode={item.toCoinCode ?? ''} showCoinCode={true} size={14} />
												{/if}
												{#if item.toNetwork}
													<span class="fs90 lh-1 text-neutral pt-[1px]">({item.toNetwork})</span>
												{/if}
											</span>
										{/if}
									</span>
								</div>

								<div class="text-default ms-auto flex flex-shrink-0 flex-col items-end justify-center gap-0.5" style="min-width:25%;">
									<div class="flex flex-wrap items-center justify-end gap-1.5">
										<span class="fs90 t-6">
											{#if item.invoiceStatus === 4}
												Due: {FormatString.Currency(item.totalValue - item.totalPaid)}
											{:else}
												{FormatString.Currency(item.totalValue)}
											{/if}
										</span>
									</div>
									<InvoiceStatus className="fs90 db" status={item.invoiceStatus} size={12} />
								</div>
							</div>
						</div>
					{/if}
				{/each}
			{:else}
				<div class="flex w-full! flex-row items-center justify-between gap-2 overflow-hidden">
					<div class="flex w-full! flex-row items-center justify-start gap-2 truncate overflow-hidden">
						<div class="fs90 flex flex-col">
							<span class="fs85">No Pending Invoices</span>
						</div>
					</div>
				</div>
			{/if}
		</div>
	</div>
{:else if isLoading}
	<div class="flex flex-col gap-2">
		<ContentLoader height="20" />
		<ContentLoader height="50" width="100%" />
		<ContentLoader height="20" className="mt-2" />
		<ContentLoader height="50" width="100%" />
	</div>
{/if}
