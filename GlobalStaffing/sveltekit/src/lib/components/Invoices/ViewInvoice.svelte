<script lang="ts">
	import { eInvoiceStatus } from '$lib/services/misc/types';
	import _ from '$lib/services/utilities/languages';
	import { Label, Button, SvgIcon } from '$lib/services/elements';
	import InvoiceStatus from './InvoiceStatus.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { Invoices, InvoicesInterface } from './services';
	import { InvoicePaySupport } from '$lib/components/Payments/services';
	import { onMount } from 'svelte';
	import { accountInformation, route } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import InvoicePay from '../modals/InvoicePay.svelte';
	import { gotoAdvanced } from '$lib/services/utilities/urls';
	import { getParam } from '$lib/services/utilities/urls';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import { goto } from '$app/navigation';
	import { Transactions } from '$components/Dashboard/services';
	let coreInvoices = new Invoices();

	let isMounted = false;
	onMount(async () => {
		let invoiceID: string = getParam('url');
		if (!invoiceID) {
			return gotoAdvanced('/invoices');
		}
		await coreInvoices.loadInvoiceByPublicID(invoiceID);
		isMounted = true;
	});

	const showClose = () => {
		if (document.referrer == '') {
			return false;
		}
		return true;
	};

	const handleInitPayInvoice = async () => {
		$InvoicePaySupport.isInvoice = true;
		// await gotoAdvanced('', { w: 'pay' }, { replaceParams: false, replaceState: false });
		await gotoAdvanced('/payments', { type: 'invoice', id: `${$InvoicesInterface.objects.loadedInvoice?.invoices?.[0]?.publicURL}` }, { replaceParams: true, replaceState: false });
	};

	const handleResetInvoice = async () => {
		await coreInvoices.payInvoicePayment($InvoicesInterface.objects.loadedInvoice, true);
		window.location.reload();
	};

	const handleDownloadReceipt = async () => {
		if (!$InvoicesInterface.objects.loadedInvoice?.invoices?.[0]?.id) {
			return;
		}
		const transactions = new Transactions();
		await transactions.getReceipt($InvoicesInterface.objects.loadedInvoice?.invoices?.[0]?.id ?? 0, true);
	};
</script>

{#if isMounted}
	{#key $InvoicesInterface.objects.loadedInvoiceTimeStamp}
		{#if $InvoicesInterface.objects.loadedInvoice}
			<div class="page_main clearfix container mt-4">
				{#if Array.isArray($InvoicesInterface.objects.loadedInvoice.invoices) && $InvoicesInterface.objects.loadedInvoice.invoices.length}
					<div class="mb-3 flex flex-col items-center justify-between md:flex-row">
						<div class="flex flex-col">
							<div class="flex items-center justify-center gap-2">
								{#if $permissions.isLoggedIn}
									<Button text="Back" kind="default" size="xs" iconSize={6} iconSizeH={6} icon="arrow-left" onClick={() => gotoAdvanced('/invoices')} />
								{/if}
								<h5 class="t-6 fl cl m0 p0">Invoice #{$InvoicesInterface.objects.loadedInvoice.invoices[0].id}</h5>
							</div>
							{#if $InvoicesInterface.objects.loadedInvoice.invoices[0].memo}
								<span>{$InvoicesInterface.objects.loadedInvoice.invoices[0].memo}</span>
							{/if}
						</div>
						<div class="align-items-md-end flex flex-col items-center">
							<span class="invoiceStatus t-6 fr cr clearfix mz8 mb-lg-0 mb-2">
								<InvoiceStatus status={$InvoicesInterface.objects.loadedInvoice.invoices[0].invoiceStatus} />
							</span>
						</div>
					</div>

					<div class="w100 mb-4 flex justify-between gap-12">
						<div class="flex flex-col items-start">
							<Label text="Invoice Information" />
							<div>{$InvoicesInterface.objects.loadedInvoice.invoices[0].toCustomer.company}</div>
							<div>{$InvoicesInterface.objects.loadedInvoice.invoices[0].toCustomer.address1}</div>
							{#if $InvoicesInterface.objects.loadedInvoice.invoices[0].toCustomer.state}
								<div>
									{$InvoicesInterface.objects.loadedInvoice.invoices[0].toCustomer.city}
									{$InvoicesInterface.objects.loadedInvoice.invoices[0].toCustomer.state}
									{$InvoicesInterface.objects.loadedInvoice.invoices[0].toCustomer.zip}
								</div>
							{/if}
							<div>{$InvoicesInterface.objects.loadedInvoice.invoices[0].toCustomer.country}</div>
							{#if $InvoicesInterface.objects.loadedInvoice.invoices[0].toCustomer.email}
								<div>{$InvoicesInterface.objects.loadedInvoice.invoices[0].toCustomer.email}</div>
							{/if}
						</div>
						<div class="flex flex-col items-end">
							<span class="db fr cb wa fs90">
								<span class="muted">Due Date:</span>
								{FormatString.Date($InvoicesInterface.objects.loadedInvoice.invoices[0].dueDate)}
							</span>
							<span class="db fr cb wa mb-lg-2 fs90 mb-0">
								<span class="muted">Expiration Date:</span>
								{FormatString.Date($InvoicesInterface.objects.loadedInvoice.invoices[0].expirationDate)}
							</span>
							{#if $InvoicesInterface.objects.loadedInvoice.invoices[0].invoiceStatus == 4}
								<span class="db fr cb wa text-success fs90">
									<span class="muted">Paid Amount:</span>
									<b>{FormatString.Currency($InvoicesInterface.objects.loadedInvoice.invoices[0].totalPaid)}</b>
								</span>
							{/if}
							<span class="db fr cb wa fs90">
								<span class="muted">Due Amount:</span>
								<b>{FormatString.Currency(Number($InvoicesInterface.objects.loadedInvoice.invoices[0].totalValue) - $InvoicesInterface.objects.loadedInvoice.invoices[0].totalPaid)}</b>
							</span>
							{#if $accountInformation.isLoggedIn}
								<span
									class="bbLink c-p t-6 fs85 mt-2 flex items-center gap-1 self-end"
									on:click={handleDownloadReceipt}
									on:keyup={(e) => e.key === 'Enter' && handleDownloadReceipt()}
									role="button"
									tabindex="0"
								>
									<SvgIcon icon="outline/file-download" className="text-primary" size={16} /> Download Receipt
								</span>
							{/if}
						</div>
					</div>

					<Label text="Items" />

					<div class="row ss b-1 b-light b-r fs90 mx-0 mb-2">
						{#each $InvoicesInterface.objects.loadedInvoice.invoices[0].items as item, i}
							<div class="bb-light col-6 col-12" class:bb-1={i < $InvoicesInterface.objects.loadedInvoice.invoices[0].items.length - 1}>
								<div class="p-2">
									<div class="row">
										<div class="col-md-6 col-12">
											<span class="muted fs80">ID: {item['id']}</span>
											<span class="db fs110">{item['item']}</span>
											<span class="db fs90">{item['description']}</span>
										</div>
										<div class="col-md-6 mt-md-0 col-12 mt-2">
											<div class="justify-content-md-end flex justify-between gap-12">
												<div class="minW20">
													<Label text="Quantity" />
													<span>{item['qty']}</span>
												</div>
												<div class="minW20">
													<Label text="Price/Unit" />
													<span>{FormatString.Currency(Number(item['price']))}</span>
												</div>
												<div class="minw15 text-right">
													<Label text="Total" />
													<span class="t-6">{FormatString.Currency(Number(Number(item['price']) * item['qty']))}</span>
												</div>
											</div>
										</div>
									</div>
								</div>
							</div>
						{/each}
					</div>

					<div class="row mb-4">
						{#if $InvoicesInterface.objects.loadedInvoice.invoices[0]['memo']}
							<div class="col-md-6 mb-md-0 col-12 mb-3">
								<Label text="Additional Note" />
								<span class="db">{$InvoicesInterface.objects.loadedInvoice.invoices[0]['memo']}</span>
							</div>
						{/if}
						<div class="col-12 {$InvoicesInterface.objects.loadedInvoice.invoices[0]['memo'] ? 'col-md-6' : ''}">
							<span class="fr cr fs110 mfs120 mfn mAlignCenter mb-1">
								<span class="muted fs90 t-6">Total:</span>
								<b class="ms-1">{FormatString.Currency($InvoicesInterface.objects.loadedInvoice.invoices[0].totalValue)}</b>
							</span>
							{#if $InvoicesInterface.objects.loadedInvoice.invoices[0].exchangeFee > 0}
								<span class="f-i fr cr fs90">
									<span class="muted">Included Exchange Fees:</span>
									<b>{FormatString.Currency($InvoicesInterface.objects.loadedInvoice.invoices[0].exchangeFee)}</b>
								</span>
							{/if}
						</div>
					</div>

					<div class="text-md-start mb-4 text-center">
						<!--None = 0
                Paid = 1
                NotPaid = 2
                Expired = 3
                PartialPaid = 4
                ExpiredPartialPaid = 5
                WaitingPayment = 6-->
						{#if $InvoicesInterface.objects.loadedInvoice['invoices'][0].invoiceStatus == 0 || $InvoicesInterface.objects.loadedInvoice['invoices'][0].invoiceStatus == 2 || $InvoicesInterface.objects.loadedInvoice['invoices'][0].invoiceStatus == 4 || $InvoicesInterface.objects.loadedInvoice['invoices'][0].invoiceStatus == 6}
							<h6 class="t-6">Unpaid Invoice</h6>
							{#if $InvoicesInterface.objects.loadedInvoice.invoices[0].invoiceStatus !== 6}
								<p>Please pay the invoice by {FormatString.Date($InvoicesInterface.objects.loadedInvoice['invoices'][0].dueDate)}.</p>
							{:else}
								<p>Waiting on payment.</p>
							{/if}
							<div class="justify-content-md-start flex flex-col justify-start gap-2 md:flex-row">
								{#if $permissions.isLoggedIn && $permissions.payment}
									<Button text="Pay Now" size="md" disabled={$InvoicesInterface.objects.loadedInvoice.invoices[0].invoiceStatus === 6} className="btn-w2" onClick={handleInitPayInvoice} />
								{/if}
								<Button
									text={$permissions.isLoggedIn && $permissions.payment ? 'Pay From External' : 'Pay'}
									size="md"
									kind={$permissions.isLoggedIn && $permissions.payment ? 'default' : 'primary'}
									className="btn-w2"
									onClick={() => coreInvoices.payInvoice()}
								/>
								{#if showClose()}
									<Button text="Close" size="md" kind="default" className="ms-auto" onClick={() => gotoAdvanced('/invoices')} />
								{/if}
							</div>
							{#if $InvoicesInterface.objects.loadedInvoice.invoices[0].invoiceStatus === 6}
								<div class="b-1 b-r mt-3 flex items-center justify-start gap-1 justify-self-start p-3">
									<SvgIcon icon="warning-black" className="text-warning" size={18} />
									<span class="t-6 db lh-1 me-2">Payment actions are disabled because a payment request was already initiated and is awaiting completion.</span>
									<Button text="Reset Invoice" size="xs" kind="primary wire" className="ms-auto" onClick={handleResetInvoice} />
								</div>
							{/if}
							{#if $permissions.isLoggedIn && !$permissions.payment}
								<div class="b-1 b-r mt-3 flex items-center justify-start gap-1 justify-self-start p-3">
									<SvgIcon icon="warning-black" className="text-warning" size={18} />
									<span class="t-6 db lh-1">External payment is the only option due to missing payment permissions on your account.</span>
								</div>
							{/if}
						{:else if $permissions.isLoggedIn}
							{#if showClose()}
								<Button text="Close" size="md" kind="primary btn-w1" onClick={() => gotoAdvanced('/invoices')} />
							{/if}
						{/if}
					</div>
				{:else}
					<h3>Invoice not found</h3>
					<p>Invoice was not found. Please contact our support.</p>
				{/if}
			</div>
		{/if}
	{/key}
{:else}
	<div class="page_main clearfix container mt-4">
		<ActivityLoader />
	</div>
{/if}
<!-- {#if modalOpen}
	<svelte:component this={modalComponent} bind:open={modalOpen} data={passData} />
{/if} -->

{#if $InvoicesInterface.modal.modalOpen && $InvoicesInterface.modal.invoice}
	<InvoicePay bind:open={$InvoicesInterface.modal.modalOpen} invoice={$InvoicesInterface.modal.invoice} availableAssets={$InvoicesInterface.modal.payment} {coreInvoices} />
{/if}

<style>
	:global(.invoiceQR_sm img) {
		max-width: 50px;
	}
</style>
