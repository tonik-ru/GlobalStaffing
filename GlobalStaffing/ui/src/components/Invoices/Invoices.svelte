<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { FormatString } from '../../services/utilities/format';
	import { Dates } from '../../services/utilities/Dates';
	import { Button, Context, DataGrid, Label, Link, Device, ModalHandler, Ticket } from './../../services/elements';
	import Invoice from './Invoice.svelte';
	import InvoiceStatus from './InvoiceStatus.svelte';
	import PageTitle from './../PageTitle.svelte';
	import { device } from '../../services/utilities/general';
	import { Invoices, InvoicesInterface } from './services';
	import { onMount } from 'svelte';
	import MissingData from '../MissingData.svelte';

	const invoices = new Invoices();

	// let modalOpen = false;
	// let modalComponent;

	let passAction = undefined;

	$: if (passAction != undefined) {
		if (passAction == 'reload') invoices.loadInvoices();
		passAction = undefined;
	}

	onMount(async () => {
		invoices.loadInvoices();
	});

	const viewInvoice = (id) => {
		window.open('/invoice?url=' + id, '_blank');
	};

	const invoiceURL = (id) => {
		return window.location.origin + '/invoice?url=' + id;
	};

	const rowActions = (event, show) => {
		let target;
		if (event) {
			target = event.target.querySelector('.opacity0');
		}
		if (target) {
			show ? target.classList.add('opacity1') : target.classList.remove('opacity1');
		}
	};
</script>

<!-- ##################### -->

<PageTitle
	title={!$InvoicesInterface.states.editInvoice
		? 'Invoices'
		: !$InvoicesInterface.states.invoiceID || $InvoicesInterface.states.invoiceID == -1
		? 'New Invoice'
		: 'Invoice #' + $InvoicesInterface.states.invoiceID}>
	<svelte:fragment slot="button">
		{#if !$InvoicesInterface.states.editInvoice}
			<Button text="New Invoice" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => invoices.loadInvoice(-1)} />
		{/if}
	</svelte:fragment>
</PageTitle>

<div class="container mb-5">
	{#if $InvoicesInterface.states.hasIncoming && $InvoicesInterface.objects.incomingInvoices.length > 0 && !$InvoicesInterface.states.editInvoice}
		<h6 class="mb-0 mb-md-3">Received Invoices</h6>
		<div class="mb-4 dt w100">
			<DataGrid search>
				<Device type="desktop,tablet">
					<div class="grid-header">
						<div class="grid-column">Invoice Date</div>
						<div class="grid-column">ID</div>
						<div class="grid-column">From</div>
						<div class="grid-column">Amount</div>
						<div class="grid-column">Status</div>
						<div class="grid-column action" />
					</div>
				</Device>
				{#each $InvoicesInterface.objects.incomingInvoices as invoice}
					<div class="grid-row flex-wrap" on:mouseenter={(event) => rowActions(event, true)} on:mouseleave={(event) => rowActions(event, false)}>
						<div class="grid-column mor3 flex-1">
							<Device type="mobile"><Label text="Invoice Date" className="fs80 my-1" /></Device>
							<span class="db lh-1 dmt--1">{FormatString.Date(invoice['invoiceDate'])}</span>
							<span class="fs80 muted db lh-1">{Dates.DueDays(invoice['invoiceDate'], invoice['dueDate'])}</span>
						</div>
						<div class="grid-column mor1 mfs80 mw100"><Link text={invoice['id']} onClick={() => viewInvoice(invoice['publicURL'])} /></div>
						<div class="grid-column mor2 mfs110 mt-6 mw100">{invoice['toCustomer']['company']}</div>
						<div class="grid-column mor4 flex-1">
							<Device type="mobile"><Label text="Amount" className="fs80 m0 my-1" /></Device>
							{FormatString.Currency(invoice['totalValue'])}
						</div>
						<div class="grid-column mor5 flex-1">
							<Device type="mobile"><Label text="Status" className="fs80 my-1" /></Device>
							<Link kind="default" className="db fl cb" onClick={() => invoices.showPaymentMehods(invoice['id'])}><InvoiceStatus status={invoice['invoiceStatus']} /></Link>
						</div>
						<div class="grid-column action">
							<div class="d-flex gap-1 justify-content-end">
								<div class="d-flex gap-1 {$device.mobile ? '' : 'opacity0'} align-items-center">
									<Button
										size="sm"
										text={invoice['invoiceStatus'] == 2 || invoice['invoiceStatus'] == 4 ? 'Pay' : 'View'}
										kind="primary"
										data-tip="Pay Invoice"
										onClick={() => viewInvoice(invoice['publicURL'])} />
									<Button icon="clipboard" size="sm" kind="default" data-tip="Copy Invoice Link" clipboard={String(invoiceURL(invoice['publicURL']))} />
								</div>
							</div>
						</div>
					</div>
				{/each}
			</DataGrid>
		</div>
	{/if}

	{#if !$InvoicesInterface.states.editInvoice}
		{#if $InvoicesInterface.states.hasOutgoing && $InvoicesInterface.objects.outgoingInvoices.length > 0}
			<h6 class="mb-0 mb-md-3">Outgoing Invoices</h6>
			<DataGrid search>
				<Device type="desktop,tablet">
					<div class="grid-header">
						<div class="grid-column">Invoice Date</div>
						<div class="grid-column">ID</div>
						<div class="grid-column">Client</div>
						<div class="grid-column">Amount</div>
						<div class="grid-column">Status</div>
						<div class="grid-column action" />
					</div>
				</Device>
				{#each $InvoicesInterface.objects.outgoingInvoices as invoice}
					<div class="grid-row flex-wrap" on:mouseenter={(event) => rowActions(event, true)} on:mouseleave={(event) => rowActions(event, false)}>
						<div class="grid-column mor3 flex-1">
							<Device type="mobile"><Label text="Invoice Date" className="fs80 my-1" /></Device>
							{FormatString.Date(invoice['invoiceDate'])}
						</div>
						<div class="grid-column mor1 mfs80 mw100"><Link text={invoice['id']} onClick={() => viewInvoice(invoice['publicURL'])} /></div>
						<div class="grid-column mor2 mfs110 mt-6 mw100">{invoice['recipient']['company']}</div>
						<div class="grid-column mor4 flex-1">
							<Device type="mobile"><Label text="Amount" className="fs80 m0 my-1" /></Device>
							{FormatString.Currency(invoice['totalValue'])}
						</div>
						<div class="grid-column mor5 flex-1">
							<Device type="mobile"><Label text="Status" className="fs80 my-1" /></Device>
							<Link kind="default" className="db fl cb" onClick={() => invoices.showPaymentMehods(invoice['id'])}><InvoiceStatus status={invoice['invoiceStatus']} /></Link>
						</div>
						<div class="grid-column action">
							<div class="d-flex gap-1 justify-content-end">
								<Device type="desktop">
									<div class="d-flex gap-1 opacity0 align-items-center">
										<Button icon="eye" size="sm" kind="default" data-tip="View Invoice" onClick={() => viewInvoice(invoice['publicURL'])} />
										<Button icon="clipboard" size="sm" kind="default" data-tip="Copy Invoice Link" clipboard={String(invoiceURL(invoice['publicURL']))} />
										{#if invoice['invoiceStatus'] != 1 && invoice['invoiceStatus'] != 6}
											<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit Invoice" onClick={() => invoices.loadInvoice(invoice['id'])} />
										{/if}
									</div>
								</Device>
								<Context
									items={[
										invoice['invoiceStatus'] != 1 && invoice['invoiceStatus'] != 6 ? { text: 'Edit Invoice', onClick: () => invoices.loadInvoice(invoice['id']) } : undefined,
										{ text: 'View Invoice', onClick: () => viewInvoice(invoice['publicURL']) },
										{ text: 'Find Unclaimed Transaction', onClick: () => invoices.findUnclaimed(invoice['id']) },
										{ text: 'Delete', onClick: () => invoices.deleteInvoice(invoice['id']) },
									]} />
							</div>
						</div>
					</div>
				{/each}
			</DataGrid>
			<br /><br /><br />
		{:else if $InvoicesInterface.states.missingData}
			<MissingData title="No Invoices" text="Add your first invoice." buttonText="New Invoice" onClick={() => invoices.loadInvoice()} />
		{/if}
	{:else}
		<svelte:component this={Invoice} bind:passAction />
	{/if}

	{#if $InvoicesInterface.objects.modal && $InvoicesInterface.objects.modal.modalOpen && $InvoicesInterface.objects.paymentMethods}
		<ModalHandler type="Modal" title="Invoice Status" width="550" bind:open={$InvoicesInterface.objects.modal.modalOpen} kind="noaction">
			<Label text="Recipient Information" />
			<div class="row g-3 mb-4">
				<div class="col-12 col-lg-6">
					<span class="fs110 t-6 db">{$InvoicesInterface.objects.paymentMethods['recipient'].company}</span>
					<span class="db">{$InvoicesInterface.objects.paymentMethods['recipient'].address1}</span>
					<span class="db"
						>{$InvoicesInterface.objects.paymentMethods['recipient'].city}
						{$InvoicesInterface.objects.paymentMethods['recipient'].state}
						{$InvoicesInterface.objects.paymentMethods['recipient'].zip}</span>
					<span class="db">{$InvoicesInterface.objects.paymentMethods['recipient'].email}</span>
				</div>
				<div class="col-12 col-lg-6 text-end">
					<span class="fs100 t-6 d-flex justify-content-end mb-1">
						<InvoiceStatus className="fs90 db" status={$InvoicesInterface.objects.paymentMethods['invoiceStatus']} />
					</span>
					<span class="fs90 db">Invoice Total: {FormatString.Currency($InvoicesInterface.objects.paymentMethods['totalValue'])}</span>
					{#if $InvoicesInterface.objects.paymentMethods['totalPaid'] > 0}
						<span class="db fs90">Paid Amount: {$InvoicesInterface.objects.paymentMethods['totalPaid']}</span>
					{/if}
					<span class="db fs90">Due Date: {FormatString.Date($InvoicesInterface.objects.paymentMethods['dueDate'])}</span>
				</div>
			</div>
		</ModalHandler>
	{/if}

	{#if $InvoicesInterface.unclaimedTransactions && $InvoicesInterface.unclaimedTransactions.length > 0}
		<ModalHandler type="Modal" title="Map Transction to Invoice" validate="mapTransactionsList" width="800" bind:open={$InvoicesInterface.unclaimedModal} on:submit={() => invoices.mapUnclaimer()}>
			{#if $InvoicesInterface.unclaimedCurrentInvoice}
				<table class="styled wa tiny ss bg-white mb-5">
					<tr>
						<td>Invoice ID:</td>
						<td>{$InvoicesInterface.unclaimedCurrentInvoice.id}</td>
					</tr>
					<tr>
						<td>Invoice Amount:</td>
						<td>{FormatString.Currency($InvoicesInterface.unclaimedCurrentInvoice.totalValue)}</td>
					</tr>
					<tr>
						<td>Invoice Date:</td>
						<td>{FormatString.Date($InvoicesInterface.unclaimedCurrentInvoice.invoiceDate)}</td>
					</tr>
					<tr>
						<td>Recipient:</td>
						<td
							>{$InvoicesInterface.unclaimedCurrentInvoice.recipient.name}{$InvoicesInterface.unclaimedCurrentInvoice.recipient.email
								? ` (${$InvoicesInterface.unclaimedCurrentInvoice.recipient.email})`
								: ''}</td>
					</tr>
				</table>

				<h6>Unclaimed Transactions:</h6>
				<p>We found these unclaimed transactions that you can map to your invoice.</p>
				<div id="mapTransactionsList" class="d-flex flex-column gap-2 mt-4">
					{#each $InvoicesInterface.unclaimedTransactions as transaction, i}
						{#if i < 21}
							<Ticket value={transaction.txId} selectable group="a1" on:select={() => invoices.selectUnclaimedTransaction(transaction)}>
								<div class="d-flex flex-column gap-1">
									<span class="t-6 lh-1 ns {transaction.matchPercent > 80 ? 'fs120 text-success' : transaction.matchPercent > 50 ? 'fs110 text-warning' : 'fs100 text-danger'}">
										<span>{transaction.matchPercent}%</span> match
									</span>
									<span class="lh-1 fs100 mb-1 ">
										<span class="text-muted ns">Amount: </span>{FormatString.Currency(transaction.amountFiat)} ({transaction.amount + ' ' + transaction.coinCode})
									</span>
									<span class="lh-1 fs80 "><span class="text-muted ns">Network: </span>{transaction.network}</span>
									<span class="lh-1 fs80 "><span class="text-muted ns">TXID: </span>{transaction.txId}</span>
								</div>
							</Ticket>
						{/if}
					{/each}
				</div>
			{/if}
		</ModalHandler>
	{/if}
</div>
